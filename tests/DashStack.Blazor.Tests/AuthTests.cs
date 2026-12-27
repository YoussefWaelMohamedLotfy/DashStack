using Bunit;

using DashStack.Blazor.Features.Auth;
using DashStack.Blazor.Features.Auth.Models;
using DashStack.Blazor.Features.Auth.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class AuthTests
{
    [Test]
    public async Task MockAuthServiceSignInReturnsSuccessAndRootRoute()
    {
        var service = new MockAuthService();
        var request = new LoginRequest
        {
            Email = "admin@dashstack.io",
            Password = "Password123!",
        };

        var result = await service.SignInAsync(request);

        await Assert.That(result.Succeeded).IsTrue();
        await Assert.That(result.RedirectRoute).IsEqualTo("/");
    }

    [Test]
    public async Task LoginPageRendersHeadingAndLinks()
    {
        await using BunitContext context = new();
        context.Services.AddSingleton<IAuthService, MockAuthService>();

        var cut = context.Render<LoginPage>();

        await Assert.That(cut.Find("h1").TextContent.Trim()).IsEqualTo("Login to Account");
        await Assert.That(cut.Markup).Contains("/register");
        await Assert.That(cut.Markup).Contains("/forgot-password");
    }

    [Test]
    public async Task RegisterPageRendersHeadingAndLoginLink()
    {
        await using BunitContext context = new();
        context.Services.AddSingleton<IAuthService, MockAuthService>();

        var cut = context.Render<RegisterPage>();

        await Assert.That(cut.Find("h1").TextContent.Trim()).IsEqualTo("Create an Account");
        await Assert.That(cut.Markup).Contains("/login");
    }
}
