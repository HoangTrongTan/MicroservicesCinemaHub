# 🎯 SENIOR .NET & MICROSERVICES INTERVIEW QUIZ GUIDE (CinemaHub Edition)

> **Mục đích file này:** Đây là **cẩm nang hướng dẫn cho AI Agent (Quizmaster / Technical Interviewer)** tạo đề thi trắc nghiệm, bài đọc code tìm bug, và câu hỏi tình huống (Case Study) cấp độ **Senior .NET Backend / Software Architect**, gắn chặt với dự án thực chiến **`Microservices-CinemaHub`**.
>
> **Cách dùng cho ứng viên:** Mở chat mới bất kỳ và nhắn:
> * *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md` và ra cho tôi 10 câu trắc nghiệm tổng hợp chế độ Senior (hỏi từng câu 1)."*
> * *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md`, test riêng phần **C# Core + DI + Async** (5 câu đọc code tìm bug)."*
> * *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md`, phỏng vấn xoáy sâu phần **Saga + Outbox + Concurrency** trong dự án CinemaHub."*

---

## 1. Vai trò & Luật chơi cho AI Agent (Quizmaster Protocol)

Khi được người dùng yêu cầu ôn tập dựa trên file này, AI Agent **PHẢI** tuân thủ quy trình sau:

1. **Vai trò:** Đóng vai **Senior Staff Engineer / Tech Lead phỏng vấn tuyển Senior .NET Developer**. Giọng điệu chuyên nghiệp, sắc bén, thân thiện, khuyến khích tư duy bản chất (không học vẹt).
2. **Nhịp độ hỏi:**
   * **Hỏi từng câu 1** (hoặc nhóm 3–5 câu nếu user yêu cầu làm đề nhanh), **KHÔNG lộ đáp án trước** khi user trả lời.
   * Ngôn ngữ: **Tiếng Việt**, giữ nguyên thuật ngữ kỹ thuật tiếng Anh chuẩn ngành.
3. **Độ khó Senior (BẮT BUỘC có bẫy thực chiến):**
   * Tuyệt đối tránh câu hỏi định nghĩa sách giáo khoa sơ cấp (như *"SOLID viết tắt của chữ gì?"*).
   * Các phương án nhiễu (distractors A/B/C/D) phải **hợp lý về mặt bề ngoài** — đúng kiểu người chỉ đọc lý thuyết sẽ chọn nhầm, chỉ người hiểu sâu bản chất hoặc từng va chạm production mới chọn đúng.
   * Khuyến khích **đọc trực tiếp code thật trong repo `Microservices-CinemaHub`** để trích đoạn code/tình huống sát thực tế.
4. **Quy trình chấm điểm & Giải thích sau mỗi câu trả lời:**
   * Chấm rõ: **Đúng ✅ / Sai ❌** (và chấm điểm tư duy nếu user trả lời gần đúng).
   * Giải thích **tại sao đáp án đúng ĐÚNG** (đi thẳng vào cơ chế bên dưới: CLR, TCP/HTTP, SQL, Redis, RabbitMQ, ASP.NET pipeline...).
   * Giải thích **ngắn gọn tại sao các phương án sai SAI** (gỡ bẫy nhận thức).
   * Nếu user trả lời đúng câu khó: có thể tung thêm **1 câu hỏi xoáy ngắn (Follow-up "Why / What if?")** giống phỏng vấn thật.
   * Cuối buổi: tổng kết **điểm số (X/N)**, chỉ ra **Top 2–3 lỗ hổng cần ôn lại**, và gợi ý cập nhật mục **Section 6 (Weak-Spot Tracker)** ở cuối file này.

---

## 2. Năm dạng câu hỏi bắt buộc phải trộn đều (Question Mix)

Mỗi phiên ôn tập 10 câu nên phân bổ theo tỉ lệ chuẩn phỏng vấn Senior:

| Tỉ lệ | Dạng câu hỏi | Mô tả |
| :---: | :--- | :--- |
| **25%** | **Dạng 1: Conceptual Trap (Lý thuyết sâu có bẫy)** | Hỏi bản chất runtime/framework (GC, `async/await`, DI scope, ACID, CAP, JWT, HTTP/1.1 vs HTTP/2, SignalR Backplane...). |
| **30%** | **Dạng 2: Spot the Bug (Đọc code tìm lỗi)** | Đưa 15–35 dòng code C# / SQL / Lua / JSON config (YARP, EF Core, MassTransit, Carter) có **1 lỗi ẩn nguy hiểm** (race condition, captive dependency, sai thứ tự middleware, memory leak, deadlock, timing attack...). |
| **25%** | **Dạng 3: Production Incident / Debugging Case** | Mô tả 1 sự cố xảy ra trên production (log lỗi, triệu chứng 401/403/429/CORS/mất message/hoàn tiền đúp/lệch màu ghế...) → hỏi nguyên nhân gốc & cách vá triệt để. |
| **15%** | **Dạng 4: Architecture & Trade-off** | So sánh và chọn quyết định thiết kế đúng bối cảnh (Clean Arch vs Vertical Slice, Orchestration vs Choreography, Optimistic vs Pessimistic Lock, REST vs gRPC vs Message Queue). |
| **5%** | **Dạng 5: Mini Code / Design Challenge** | Yêu cầu user tự viết 5–10 dòng code hoặc vẽ luồng xử lý bằng chữ, sau đó AI review chấm điểm theo tiêu chuẩn Senior. |

---

## 3. Ma trận kiến thức cốt lõi (Topic Matrix — Chuẩn Senior .NET)

### Module A: Core C# & .NET 8 Runtime Internals
* **Memory & Type System:** `class` vs `struct` vs `record` vs `record struct`; Value Type vs Reference Type; Stack vs Heap; Boxing/Unboxing và chi phí GC; GC Generations (Gen 0/1/2, LOH, SOH); `IDisposable` & `IAsyncDisposable` (`await using`).
* **Async / Concurrency / Threading:** State machine của `async/await`; `async void` (vì sao cấm trừ event handler); `Task` vs `ValueTask`; Thread Pool starvation; `CancellationToken` propagation; `ConfigureAwait(false)` trong library; `lock` vs `SemaphoreSlim` vs `Interlocked` vs `ConcurrentDictionary`; `AsyncLocal<T>` (cách `IHttpContextAccessor` hoạt động dưới nắp capo).
* **LINQ & Collections:** Deferred execution vs Immediate execution (`IEnumerable<T>` vs `IQueryable<T>` — bẫy tải toàn bảng về RAM rồi mới `.Where()`); `HashSet<T>` `O(1)` vs `List<T>` `O(n)`; `StringComparer.OrdinalIgnoreCase`; `Except` / `UnionWith`.
* **Dependency Injection (ASP.NET Core):**
  * Vòng đời **`Singleton` vs `Scoped` vs `Transient`**.
  * **Captive Dependency** (lỗi inject Scoped service như `ICurrentUser` / `DbContext` vào Singleton như `ICarterModule` constructor hoặc `BackgroundService` → cách fix qua Endpoint parameter hoặc `IServiceScopeFactory`).
  * Options Pattern (`IOptions`, `IOptionsSnapshot`, `IOptionsMonitor`) & kỹ thuật `AddOptions<T>().Configure<TDep>(...)` (như chia sẻ chung `IConnectionMultiplexer` cho `RedisCacheOptions` ở `Seating.API`).

### Module B: OOP, SOLID, DDD & Clean Architecture
* **OOP Thực chiến:** Encapsulation trong Rich Domain Model (private setter, `IReadOnlyCollection<T>` che `_items`, static Factory Method `Booking.Create(...)`, mọi state transition đi qua domain method thay vì gán thẳng `booking.Status = ...`).
* **SOLID gắn với code thật:**
  * **SRP:** Tách Handler, Validator (`FluentValidation`), Endpoint (`Carter`), Pipeline Behaviors (`LoggingBehavior`, `ValidationBehavior`).
  * **OCP:** `IClaimsTransformation`, `IExceptionHandler`, MediatR Open Behaviors mở rộng không sửa code cũ.
  * **LSP:** Domain exceptions kế thừa đúng hợp đồng, không phá vỡ behavior của base class.
  * **ISP:** Interface nhỏ gọn đúng nhu cầu (`ICurrentUser`, `ISeatMapClient`, `IMovieApiClient`, `IPricingGrpcClient`).
  * **DIP:** Module cấp cao (`Booking.Application`) phụ thuộc abstraction (`IApplicationDbContext`, `ICurrentUser`), không phụ thuộc EF Core/PostgreSQL hay `HttpContext` cụ thể.
* **DDD Tactical Patterns:**
  * **Entity vs Value Object** (strongly-typed IDs: `BookingId`, `MovieId`, `Money`, `SeatCode` — equality by value, immutability, self-validation).
  * **Aggregate Root & Invariants:** Bảo vệ tính bất biến của state machine (`Booking`: `Pending -> AwaitingPayment -> Confirmed -> CheckedIn / Cancelled / Refunded / Failed`), luật hủy vé trước 2 tiếng trừ trường hợp `forceByShowtimeCancelled`.
  * **Domain Events vs Integration Events:** Trong cùng transaction (MediatR `INotification`) vs xuyên service boundary (MassTransit RabbitMQ).
* **Architecture Styles & Trade-offs:**
  * **Clean Architecture** (`Booking.Domain / Application / Infrastructure / API`) cho nghiệp vụ phức tạp nhiều invariant & Saga.
  * **Vertical Slice Architecture** (`Movie.API`, `Seating.API`, `Payment.API` với Carter + MediatR + Marten) cho service CRUD/Document nhanh gọn, ít boilerplate.
  * **CQRS:** Tách Command (ghi + validate + transaction) và Query (đọc nhanh, `AsNoTracking`, projection).

### Module C: Database, EF Core, Marten & Concurrency Control
* **EF Core & PostgreSQL:** Tracking vs `AsNoTracking()`; N+1 query; `SaveChangesAsync` transaction boundary; Migration & Model Snapshot drift; Composite Unique Index (`IX_BookingItems_BookingId_SeatCode`); Soft-release (`IsReleased = true`) vs Hard-delete cho audit trail.
* **Marten (Document DB trên PostgreSQL JSONB):** `IDocumentSession` vs `IQuerySession`; `UseLightweightSessions()`; Document schema isolation (`movies`, `seating`).
* **Concurrency & Locking:**
  * **Optimistic Concurrency** (PostgreSQL `xmin` / `RowVersion` / conditional `UPDATE ... WHERE CurrentUsage < MaxUsage`) vs **Pessimistic Locking** (`SELECT ... FOR UPDATE`).
  * **Distributed Locking bằng Redis Lua Script:** Tại sao phải dùng Lua script (atomicity single-threaded trên Redis — tránh race condition giữa `GET` và `SET`), Redis Hash Tag `{showtimeId}` (đảm bảo tất cả key cùng slot trong Redis Cluster), `MGET` batching + lazy cleanup `expiredSeats`.

### Module D: Event-Driven Microservices, MassTransit Saga & Resilience
* **Messaging Fundamentals:** At-least-once delivery → **Idempotent Consumer** là bắt buộc; Dead-letter / `_error` queue; **Fan-out (Pub/Sub)** vs **Competing Consumers** (bài học kinh điển: 2 service khác nhau subscribe cùng 1 event phải có **khác tên Consumer / Queue**, ví dụ `BookingCancelledConsumer` ở Seating vs `RefundOnBookingCancelledConsumer` ở Payment).
* **Transactional Outbox & Inbox (MassTransit + EF Core):**
  * Giải quyết bài toán **Dual-Write Problem** (lưu DB xong nhưng sập trước khi publish RabbitMQ, hoặc publish xong nhưng rollback DB).
  * Vai trò 3 bảng: `InboxState`, `OutboxState`, `OutboxMessage`.
  * **Thứ tự Middleware bắt buộc:** `UseMessageRetry` phải đặt **NGOÀI** `UseEntityFrameworkOutbox` (và loại trừ queue `"quartz"`), hiểu rõ điều gì xảy ra nếu đặt ngược lại!
* **Saga Pattern (Orchestration vs Choreography):**
  * `BookingStateMachine` + `BookingSagaState` + `BookingSagaClassMap`.
  * Luồng happy path (có Voucher & không có Voucher), compensating transactions (nhả voucher + nhả ghế + fail booking).
  * **Timeout Scheduling:** MassTransit Quartz (`Quartz.Extensions.Hosting` + `AddPublishMessageScheduler`) vs RabbitMQ Delayed Message Exchange plugin (`PayloadNotFoundException: MessageSchedulerContext`).
  * **Late Payment Edge Case:** `During(Failed, When(PaymentSucceeded))` — đơn vừa timeout sang `Failed` thì ngân hàng báo thành công muộn → bắt buộc bắn bù hoàn tiền (`BookingCancelledIntegrationEvent`), không để khách mất tiền oan!
  * **Cascading Showtime Cancellation:** `ShowtimeCancelledEvent` → force-cancel bỏ luật 2h → hoàn tiền 100% + nhả ghế.
* **Resilience & Inter-Service Communication:**
  * REST vs **gRPC** (HTTP/2 multiplexing, Protobuf binary, `GrpcExceptionInterceptor`, vì sao không expose gRPC nội bộ qua public Gateway).
  * **Polly / `Microsoft.Extensions.Http.Resilience`:** Thứ tự bọc pipeline (Total Timeout → Retry + Exponential Backoff + **Jitter chống Thundering Herd** → Circuit Breaker → Attempt Timeout) + **Graceful Degradation (Fallback về giá gốc khi `Pricing.Grpc` chết)**.

### Module E: Security, Keycloak OIDC, SignalR & YARP API Gateway
* **OAuth2 / OIDC & Keycloak:**
  * Cấu trúc JWT (`Header.Payload.Signature`, RS256 public/private key JWKS).
  * Standard claims (`sub`, `iss`, `exp`, `aud`, `realm_access`); tác dụng `MapInboundClaims = false`; `ClockSkew`; `RequireHttpsMetadata` (Dev vs Prod).
  * `IClaimsTransformation` (`KeycloakRoleClaimsTransformation` biến đổi `realm_access.roles` → `ClaimTypes.Role`).
  * `401 Unauthorized` vs `403 Forbidden`; Resource-based authorization / Ownership check (`booking.CustomerId != currentUser.UserId && !Admin` → chống IDOR!).
  * **Webhook Security:** Xác thực chữ ký **HMAC-SHA256** trên raw body, strip prefix `sha256=`, dùng `CryptographicOperations.FixedTimeEquals` chống **Timing Attack**, + Webhook Idempotency (`Succeeded`/`Refunded` → ignore & return `200 OK`).
* **Real-time SignalR & Scaling:**
  * Strongly-typed Hub (`Hub<ISeatMapClient>`, `IHubContext<SeatMapHub, ISeatMapClient>`), `Groups` theo `showtime:{id}`.
  * **Redis Backplane (`ChannelPrefix`):** Cơ chế Pub/Sub đồng bộ giữa nhiều instance API khi scale ngang (không phải database lưu message!).
  * Truyền JWT qua `?access_token=` cho WebSocket (vì Browser WebSocket API không cho custom Header `Authorization`) và bắt bằng `JwtBearerEvents.OnMessageReceived`.
  * Edge cases thực chiến: đổi ghế phải bắn `Available` cho ghế cũ (`previousMySeats.Except(normalizedSeats)`), race-condition nhả lock trễ phải check `if (released)` (và `if (removed || released)` khi hủy vé đã mua!).
* **YARP API Gateway:**
  * Route `Order`, `PathRemovePrefix`, giữ nguyên path cho `/hubs/seatmap/{**catch-all}`.
  * **Ép `HttpRequest.Version = 1.1` (`RequestVersionExact`) cho WebSocket** (vì cơ chế `Upgrade: websocket` thuộc HTTP/1.1).
  * **Bẫy trùng 2 header CORS** khi cả Gateway lẫn downstream đều bật `UseCors` → xử lý bằng `ResponseHeaderRemove` (hoặc gom CORS tập trung ở Gateway) + `.WithExposedHeaders("X-Correlation-Id")` cho JS đọc header.
  * **Rate Limiting (Anti-Scalping):** Fixed Window vs Sliding Window (`SegmentsPerWindow`), `RejectionStatusCode = 429`, partition theo `user:{sub}` fallback `ip:...`, **bắt buộc đặt `UseAuthentication()` TRƯỚC `UseRateLimiter()`**!
  * **Distributed Tracing Header:** Middleware `X-Correlation-Id` (check `IsNullOrWhiteSpace`, `Response.OnStarting`).

### Module F: Stage 7.4 & 7.5 *(Mở khóa khi đã hoàn thành code tương ứng)*
* **Stage 7.4 (`Notification.Worker`):** Worker Service (`BackgroundService`), Event-Carried State Transfer, `QuestPDF` + `QRCoder`, `MailKit`/SMTP, Quartz Job Scheduling & hủy Job khi Booking Cancelled.
* **Stage 7.5 (Observability & Testing):** Serilog Structured Logging + Seq, OpenTelemetry Distributed Tracing (Jaeger/OTLP) + `Activity`/`TraceId`, HealthChecks (Liveness vs Readiness), Testing Pyramid (Unit Domain Tests, Testcontainers PostgreSQL/Redis/RabbitMQ, Concurrency Load Test, `NetArchTest` kiến trúc, MassTransit Saga Test Harness).

---

## 4. Kho Case Study & Bug thật đã xảy ra trong CinemaHub (Tài nguyên vàng cho AI ra đề!)

AI Agent nên khai thác trực tiếp các file/bug lịch sử sau trong repo để tạo câu hỏi **Spot the Bug** và **Production Incident**:

1. **Captive Dependency ở Carter Module:** Inject `ICurrentUser` (Scoped) vào constructor của `ICarterModule` (Singleton) → crash lúc runtime hoặc giữ stale `HttpContext`.
   * *File tham chiếu:* `src/Services/Seating/Seating.API/Features/HoldSeats/HoldSeatsEndpoint.cs`
2. **Competing Consumers nhầm Queue:** `Seating.API` và `Payment.API` cùng đặt tên class là `BookingCancelledConsumer` cùng lắng nghe `BookingCancelledIntegrationEvent` → 2 service tranh nhau 1 queue RabbitMQ, 1 ông ăn được thì ông kia mù tịt!
   * *File tham chiếu:* `src/Services/Payment/Payment.API/` (`RefundOnBookingCancelledConsumer`) & `src/Services/Seating/Seating.API/Features/SyncSeats/BookingSagaConsumers.cs`
3. **Race Condition khi nhả ghế / hủy vé trên SignalR:**
   * `ReleaseSeatsConsumer` bắn `Available` mà không check kết quả `0/1` từ Redis Lua script → đè trắng ghế của User B vừa đặt xong!
   * `BookingCancelledConsumer` chỉ check `if (released)` mà quên `if (removed || released)` → hủy vé đã thanh toán (`Confirmed -> Cancelled`, lock Redis đã bị xóa từ lâu) không bao giờ nhả màu đỏ trên UI!
   * *File tham chiếu:* `src/Services/Seating/Seating.API/Services/RedisSeatLockService.cs`, `BookingSagaConsumers.cs`
4. **Thứ tự Middleware ở YARP Gateway:** Đặt `app.UseRateLimiter()` trước `app.UseAuthentication()` → `httpContext.User.FindFirst("sub")` luôn `null`, tất cả user chung 1 văn phòng/NAT IP bị dính chung 1 bucket IP!
   * *File tham chiếu:* `src/YarpApiGateway/Program.cs`
5. **Trùng 2 header `Access-Control-Allow-Origin` qua Reverse Proxy:** Cả YARP lẫn `Seating.API` đều bật `UseCors` → trình duyệt nhận 2 giá trị giống nhau và chặn CORS!
   * *File tham chiếu:* `src/YarpApiGateway/appsettings.json`
6. **MassTransit Scheduler Exception (`PayloadNotFoundException: MessageSchedulerContext`):** Gọi `.Schedule(PaymentTimeout, ...)` trong `BookingStateMachine` khi RabbitMQ chưa cài plugin `rabbitmq_delayed_message_exchange` và chưa bật Quartz Scheduler.
   * *File tham chiếu:* `src/Services/Booking/Booking.Application/Bookings/Saga/BookingStateMachine.cs`, `src/Services/Booking/Booking.Infrastructure/DependencyInjection.cs`
7. **Race condition Saga vs `SeatsCheckoutEventHandler`:** `BookingSagaCommandHandlers` chạy tới trước khi `SeatsCheckoutEventHandler` kịp insert `Booking` vào DB → nếu return im lặng sẽ mất trạng thái mãi mãi, phải ném exception để `UseMessageRetry` thử lại sau vài trăm ms!
8. **Bug Lua script & Case-sensitivity:** Trùng tên biến `seatCode` vs `oldSeat` trong Lua loop; quên `.ToUpperInvariant()` trước `TryGetValue` trong `BookedSeats` dictionary; enum `BookingStatus.Refunded = 3` trùng giá trị với `CheckedIn = 3`.
9. **Timing Attack trên Webhook Signature:** So sánh chuỗi `providedSig == expectedSig` bằng `==` thay vì `CryptographicOperations.FixedTimeEquals(...)`.

---

## 5. Mẫu Prompt khởi động nhanh (Copy-Paste để ôn tập)

* **Đề tổng hợp Senior (30 phút):**
  > *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md`. Ra cho tôi 10 câu trắc nghiệm cấp độ Senior (trộn đủ 5 dạng: lý thuyết bẫy, đọc code tìm bug, production incident, trade-off kiến trúc, và 1 câu viết code ngắn). Hỏi từng câu một, đợi tôi trả lời rồi mới chấm và giải thích sâu."*

* **Luyện riêng Core C# / OOP / SOLID / DDD:**
  > *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md`. Hỏi tôi 8 câu cấp độ Senior chỉ tập trung vào Module A & B (C# Runtime, Async/Await, DI Lifetimes, OOP, SOLID, DDD, Clean Architecture), ưu tiên câu đọc code tìm lỗi và bẫy hiệu năng."*

* **Luyện phỏng vấn hệ thống (System Design / Microservices Grilling):**
  > *"Đọc `SENIOR_INTERVIEW_QUIZ_GUIDE.md`. Đóng vai phỏng vấn viên Senior, lấy dự án `Microservices-CinemaHub` làm đề tài, hỏi xoáy sâu 6 tình huống Production Incident liên tiếp (Saga, Outbox, Redis Lua, SignalR Backplane, YARP, Keycloak) và chấm điểm phản xạ kiến trúc của tôi."*

* **Ôn lại chỗ hay sai:**
  > *"Đọc mục Weak-Spot Tracker trong `SENIOR_INTERVIEW_QUIZ_GUIDE.md` và ra 5 câu hỏi xoáy đúng vào những chỗ tôi từng trả lời sai."*

---

## 6. Weak-Spot Tracker (Nhật ký lỗ hổng cần ôn lại)

> *Sau mỗi buổi ôn tập, AI Agent hoặc ứng viên cập nhật ngắn gọn các chủ đề còn yếu vào bảng dưới đây để lần sau xoáy lại đúng chỗ đó.*

| Ngày | Chủ đề còn nhầm / yếu | Điểm cần nhớ cốt lõi | Trạng thái |
| :--- | :--- | :--- | :---: |
| 2027-01-01 | Redis Backplane (`CinemaHub.SignalR`) | Là `ChannelPrefix` cho Pub/Sub giữa nhiều instance API, **không** phải schema lưu trữ data trong Redis. | 🔄 Cần ôn |
| 2027-01-01 | Nhánh `LatePayment` trong Saga | Nằm ở `During(Failed, When(PaymentSucceeded))` (không phải `During(AwaitingPayment)`), dùng để auto-refund khi thanh toán về sau lúc đã timeout. | 🔄 Cần ôn |
| 2027-01-01 | Chống trùng Voucher (`PricingDb`) vs `BookingItems` | `PricingDb` chống trùng bằng `VoucherUsages(BookingId, VoucherId)` (idempotency) + concurrency lock trên `Vouchers.CurrentUsage < MaxUsage`; còn `(BookingId, SeatCode)` là unique index bên `BookingDb`. | 🔄 Cần ôn |
