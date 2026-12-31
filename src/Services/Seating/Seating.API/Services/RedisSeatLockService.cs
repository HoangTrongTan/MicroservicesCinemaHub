namespace Seating.API.Services;
public record HoldResult(bool Success, string? ConflictingSeatCode = null, DateTimeOffset? ExpiresAt = null);
public class RedisSeatLockService(IConnectionMultiplexer redisConnectionMultiplexer)
{
    private readonly IDatabase _db = redisConnectionMultiplexer.GetDatabase();
    public static readonly TimeSpan DefaultHoldTtl = TimeSpan.FromMinutes(10);

    // Lua script 1: Check trùng -> Xóa hold cũ của user -> Khóa hold mới (100% automic!)
    private const string HoldSeatsLuaScript = """
        local userKey = KEYS[1]
        local indexKey = KEYS[2]
        local customerId = ARGV[1]
        local ttl = tonumber(ARGV[2])
        local seatPrefix = ARGV[3]

        -- 1. Soi ghế đã được booked
        local newSeats = {}
        for i = 4, #ARGV do
            local seatCode = ARGV[i]
            table.insert(newSeats, seatCode)
            local owner = redis.call('GET', seatPrefix .. seatCode)
            if owner and owner ~= customerId then
                return { 0, seatCode } -- Toang! trả về ngay ghế bị đụng độ -> 409 Config
            end
        end

        -- 3. Xóa lượt giữ ghế cũ của chính user này (nếu có)
        local oldSeatsStr = redis.call('GET', userKey);
        if oldSeatsStr then
            for oldSeat in string.gmatch(oldSeatsStr, '[^,]+') do
                local owner = redis.call('GET', seatPrefix .. oldSeat)
                if owner == customerId then
                    redis.call('DEL', seatPrefix .. oldSeat)
                    redis.call('SREM', indexKey, oldSeat)
                end
            end
        end

        -- 3. Khóa toàn bộ ghế mới kèm TTL 10 phút
        for _, seatCode in ipairs(newSeats) do
            redis.call('SET', seatPrefix .. seatCode, customerId, 'EX', ttl)
            redis.call('SADD', indexKey, seatCode)
        end

        redis.call('SET', userKey, table.concat(newSeats, ','), 'EX', ttl)
        return { 1, 'OK' }
    """;

    // Lua Script 2: Nhả toàn bộ ghế user đang giữ (dùng khi hủy tay hoặc Saga bù trừ)
    private const string ReleaseSeatsLuaScript = """
        local userKey = KEYS[1]
        local indexKey = KEYS[2]
        local customerId = ARGV[1]
        local seatPrefix = ARGV[2]

        local oldSeatsStr = redis.call('GET', userKey);
        if not oldSeatsStr then
            return 0
        end

        for oldSeat in string.gmatch(oldSeatsStr, '[^,]+') do
            local owner = redis.call('GET', seatPrefix .. oldSeat)
            if owner == customerId then 
                redis.call('DEL', seatPrefix .. oldSeat)
                redis.call('SREM', indexKey, oldSeat)
            end
        end

        redis.call('DEL', userKey)
        return 1
     """;

    private static string UserHoldKey(Guid showtimeId, Guid customerId) => $"seating:{{{showtimeId}}}:user:{customerId}";
    private static string HeldIndexKey(Guid showtimeId) => $"seating:{{{showtimeId}}}:held_index";
    private static string SeatPrefix(Guid showtimeId) => $"seating:{{{showtimeId}}}:seat:";

    public async Task<HoldResult> HoldSeatsAsync(
        Guid showtimeId, Guid customerId, IReadOnlyCollection<string> seatCodes, TimeSpan? ttl = null)
    {
        var holdDuration = ttl ?? DefaultHoldTtl;
        var keys = new RedisKey[]
        {
            UserHoldKey(showtimeId, customerId),
            HeldIndexKey(showtimeId)
        };

        var args = new List<RedisValue>{
            customerId.ToString(),
            (int)holdDuration.TotalSeconds,
            SeatPrefix(showtimeId)
        };
        args.AddRange(seatCodes.Select(s => (RedisValue)s.ToUpperInvariant()));

        var result = (RedisResult[])(await _db.ScriptEvaluateAsync(HoldSeatsLuaScript, keys, [.. args]))!;
        var isSuccess = (int)result[0] == 1;

        return isSuccess
            ? new HoldResult(true, ExpiresAt: DateTimeOffset.UtcNow.Add(holdDuration))
            : new HoldResult(false, ConflictingSeatCode: (string?)result[1]);
    }
    public async Task<bool> ReleaseHoldAsync(Guid showtimeId, Guid customerId)
    {
        var keys = new RedisKey[] { UserHoldKey(showtimeId, customerId), HeldIndexKey(showtimeId) };
        var args = new RedisValue[] { customerId.ToString(), SeatPrefix(showtimeId) };

        var result = (int)(await _db.ScriptEvaluateAsync(ReleaseSeatsLuaScript, keys, args));
        return result == 1;
    }

    // Lấy toàn bộ ghế đang bị giữ của 1 xuất chiếu: Dictionary<seacode, customerId>
    public async Task<Dictionary<string, Guid>> GetHeldSeatsAsync(Guid showtimeId)
    {
        var indexKey = HeldIndexKey(showtimeId);
        var members = await _db.SetMembersAsync(indexKey);
        if (members.Length == 0) return [];

        var prefix = SeatPrefix(showtimeId);
        var seatKeys = members.Select(m => (RedisKey)(prefix + m)).ToArray();
        var values = await _db.StringGetAsync(seatKeys); // MGET đọc nhiều key

        var activeHolds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var expiredSeats = new List<RedisValue>();

        for (int i =0; i < members.Length; i ++)
        {
            if (values[i].HasValue && Guid.TryParse(values[i], out var ownerId))
            {
                activeHolds[members[i]!] = ownerId;
            } else
            {
                expiredSeats.Add(members[i]);
            }
        }

        if (expiredSeats.Count > 0)
            await _db.SetRemoveAsync(indexKey, [.. expiredSeats]);

        return activeHolds;
    }

    // lấy lượt giữ hiện tại của 1 user
    public async Task<SeatHold?> GetUserHoldAsync(Guid showtimeId, Guid customerId)
    {
        var userKey = UserHoldKey(showtimeId, customerId);
        var seatStr = await _db.StringGetAsync(userKey);
        if (!seatStr.HasValue) return null;

        var ttl = await _db.KeyTimeToLiveAsync(userKey) ?? TimeSpan.Zero;
        var seats = seatStr.ToString().Split(",", StringSplitOptions.RemoveEmptyEntries).ToList();

        return new SeatHold(showtimeId, customerId, seats, DateTimeOffset.UtcNow.Add(ttl));
    }
}