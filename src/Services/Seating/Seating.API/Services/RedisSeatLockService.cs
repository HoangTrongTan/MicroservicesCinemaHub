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
        for i = 4, $ARGV do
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
                    redis.call('SADD', indexKey, seatCode)
                end
            end
        end

        -- 3. Khóa toàn bộ ghế mới kèm TTL 10 phút
        for _, seatCode in ipairs(newSeats) do
            redis.call('SET', seatPrefix .. seatCode, customerId, 'EX', ttl)
            redis.call('SADD', indexKey, seatCode)
        end

        redis.call('SET', userKey, table.concat(newSeats), ',', 'EX', ttl)
        return { 1, 'OK' }
    """;

    // Lua Script 2: Nhả toàn bộ ghế user đang giữ (dùng khi hủy tay hoặc Saga bù trừ)
    private const string ReleaseSeatsLuaScript = """
        local userKey = KEYS[1]
        local indexKey = KEYS[2]
        local customerId = ARGV[1]
        local seatPrefix = ARGV[2]

        local oldSeatsStr = redis.call('GET', userKey);
        if not oldSeatsDtr then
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
}