using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using PharmacyProjectGRA.Api.Infrastructure;

namespace PharmacyProjectGRA.Tests;

public sealed class ApiExceptionHandlerTests
{
    [Fact]
    public async Task UnauthorizedAccessException_ReturnsUnauthorized()
    {
        var handler = new ApiExceptionHandler(
            NullLogger<ApiExceptionHandler>.Instance,
            new TestHostEnvironment());
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            context,
            new UnauthorizedAccessException("Invalid email or password."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "PharmacyProjectGRA.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
