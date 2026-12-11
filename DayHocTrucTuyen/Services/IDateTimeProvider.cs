namespace DayHocTrucTuyen.Services;

/// <summary>
/// Trừu tượng hóa nguồn thời gian hệ thống để các hàm kiểm thử (Unit Test) có thể giả lập thời gian qua Moq,
/// tránh lỗi flaky test do phụ thuộc trực tiếp vào DateTime.Now.
/// </summary>
public interface IDateTimeProvider
{
    DateTime Now { get; }
    DateTime UtcNow { get; }
}

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime Now => DateTime.Now;
    public DateTime UtcNow => DateTime.UtcNow;
}
