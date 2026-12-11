using System.Security.Claims;
using DayHocTrucTuyen.CustomAuthorization;
using DayHocTrucTuyen.Services;
using Microsoft.AspNetCore.Authorization;
using Moq;

namespace DayHocTrucTuyen.Tests;

/// <summary>
/// Unit Test chuẩn AAA dùng Moq cho PermissionHandler (phụ thuộc IPermissionService).
/// Xác minh cả trường hợp hợp lệ (Times.Once) và trường hợp chặn sớm không gọi Service (Times.Never).
/// </summary>
public class PermissionHandlerMoqTests
{
    [Fact]
    public async Task HandleRequirementAsync_ChuaDangNhap_KhongSucceedVaKhongGoiPermissionService()
    {
        // Arrange
        var mockPermissionService = new Mock<IPermissionService>();
        var handler = new PermissionHandler(mockPermissionService.Object);
        var requirement = new PermissionRequirement(PermissionCodes.ExamsManage);
        var anonymousUser = new ClaimsPrincipal(new ClaimsIdentity()); // IsAuthenticated == false
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, anonymousUser, resource: null);

        // Act
        await handler.HandleAsync(authContext);

        // Assert
        Assert.False(authContext.HasSucceeded);
        mockPermissionService.Verify(
            s => s.UserHasPermissionAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleRequirementAsync_ThieuClaimNameIdentifier_KhongSucceedVaKhongGoiPermissionService()
    {
        // Arrange
        var mockPermissionService = new Mock<IPermissionService>();
        var handler = new PermissionHandler(mockPermissionService.Object);
        var requirement = new PermissionRequirement(PermissionCodes.CoursesCreate);
        var identityWithoutId = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "GiaoVien") }, "TestAuth");
        var principal = new ClaimsPrincipal(identityWithoutId);
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, principal, resource: null);

        // Act
        await handler.HandleAsync(authContext);

        // Assert
        Assert.False(authContext.HasSucceeded);
        mockPermissionService.Verify(
            s => s.UserHasPermissionAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("U000001", PermissionCodes.UsersManage, true)]
    [InlineData("U000002", PermissionCodes.ExamsManage, true)]
    [InlineData("U000002", PermissionCodes.GradesEdit, true)]
    [InlineData("U000003", PermissionCodes.ExamsTake, true)]
    [InlineData("U000003", PermissionCodes.GradesView, true)]
    [InlineData("U000003", PermissionCodes.ExamsManage, false)]
    [InlineData("U000003", PermissionCodes.UsersManage, false)]
    [InlineData("U000002", PermissionCodes.UsersManage, false)]
    public async Task HandleRequirementAsync_NguoiDungDaDangNhap_TraVeKetQuaDungTheoPermissionService(
        string maNd,
        string permissionCode,
        bool hasPermission)
    {
        // Arrange
        var mockPermissionService = new Mock<IPermissionService>();
        mockPermissionService
            .Setup(s => s.UserHasPermissionAsync(maNd, permissionCode, It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasPermission);

        var handler = new PermissionHandler(mockPermissionService.Object);
        var requirement = new PermissionRequirement(permissionCode);
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, maNd) }, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, principal, resource: null);

        // Act
        await handler.HandleAsync(authContext);

        // Assert
        Assert.Equal(hasPermission, authContext.HasSucceeded);
        mockPermissionService.Verify(
            s => s.UserHasPermissionAsync(maNd, permissionCode, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
