using Bunit;

using DashStack.Blazor.Features.Auth;
using DashStack.Blazor.Features.Auth.Models;
using DashStack.Blazor.Features.Auth.Services;

using Microsoft.AspNetCore.Components;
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
    public async Task MockAuthServiceRequestPasswordResetReturnsForgotPasswordRoute()
    {
        var service = new MockAuthService();
        var request = new ForgotPasswordRequest
        {
            Email = "admin@dashstack.io",
        };

        var result = await service.RequestPasswordResetAsync(request);

        await Assert.That(result.Succeeded).IsTrue();
        await Assert.That(result.RedirectRoute).IsEqualTo("/forgot-password");
    }

    [Test]
    public async Task AuthLayoutRendersErrorUiAndThemeToggle()
    {
        await using BunitContext context = new();
        context.Services.AddBootstrapBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");
        context.JSInterop.Setup<string>("dashStackTheme.set", "dark").SetResult("dark");

        var cut = context.Render<AuthLayout>(parameters =>
            parameters.Add(layout => layout.Body, builder => builder.AddContent(0, "Body content")));

        await Assert.That(cut.Find("#blazor-error-ui")).IsNotNull();
        var toggle = cut.Find(".ds-auth-theme-toggle");
        await Assert.That(toggle.GetAttribute("aria-label")).IsEqualTo("Switch to dark mode");

        await toggle.ClickAsync();

        await Assert.That(cut.Find(".ds-auth-theme-toggle").GetAttribute("aria-label")).IsEqualTo("Switch to light mode");
    }

    [Test]
    public async Task LoginPageRendersHeadingLinksAndAccessibilityAttributes()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();

        var cut = context.Render<LoginPage>();

        await Assert.That(cut.Find("h1").TextContent.Trim()).IsEqualTo("Login to Account");
        await Assert.That(cut.Markup).Contains("/register");
        await Assert.That(cut.Markup).Contains("/forgot-password");
        await Assert.That(cut.Markup).Contains("Forgot Password?");
        await Assert.That(cut.Markup).DoesNotContain("Forget Password?");
        await Assert.That(cut.Find("form").HasAttribute("novalidate")).IsTrue();
        await Assert.That(cut.Find("#login-email").GetAttribute("autocomplete")).IsEqualTo("email");
        await Assert.That(cut.Find("#login-password").GetAttribute("autocomplete")).IsEqualTo("current-password");
        await Assert.That(cut.Find("label[for='login-remember']").ClassList).Contains("ds-auth-check-label");
        await Assert.That(cut.Find("label[for='login-remember']").ClassList).DoesNotContain("text-secondary");
    }

    [Test]
    public async Task RegisterPageRendersHeadingLoginLinkAndAccessibilityAttributes()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();

        var cut = context.Render<RegisterPage>();

        await Assert.That(cut.Find("h1").TextContent.Trim()).IsEqualTo("Create an Account");
        await Assert.That(cut.Markup).Contains("/login");
        await Assert.That(cut.Find("form").HasAttribute("novalidate")).IsTrue();
        await Assert.That(cut.Find("#register-email").GetAttribute("autocomplete")).IsEqualTo("email");
        await Assert.That(cut.Find("#register-username").GetAttribute("autocomplete")).IsEqualTo("username");
        await Assert.That(cut.Find("#register-password").GetAttribute("autocomplete")).IsEqualTo("new-password");
        await Assert.That(cut.Find("label[for='register-terms']").ClassList).Contains("ds-auth-check-label");
        await Assert.That(cut.Find("label[for='register-terms']").ClassList).DoesNotContain("text-secondary");
    }

    [Test]
    public async Task ForgotPasswordPageRendersHeadingLinkAndAccessibilityAttributes()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();

        var cut = context.Render<ForgotPasswordPage>();

        await Assert.That(cut.Find("h1").TextContent.Trim()).IsEqualTo("Reset Password");
        await Assert.That(cut.Markup).Contains("/login");
        await Assert.That(cut.Find("form").HasAttribute("novalidate")).IsTrue();
        await Assert.That(cut.Find("#forgot-email").GetAttribute("autocomplete")).IsEqualTo("email");
    }

    [Test]
    public async Task LoginPageShowsValidationMessagesWithoutCallingServiceWhenInvalid()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService();
        context.Services.AddScoped<IAuthService>(_ => stub);

        var cut = context.Render<LoginPage>();

        await cut.Find("form").SubmitAsync();

        await Assert.That(stub.SignInCalls).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Email address is required.");
        await Assert.That(cut.Markup).Contains("Password is required.");
        var messages = cut.FindAll(".validation-message");
        await Assert.That(messages.Count).IsEqualTo(2);
        foreach (var message in messages)
        {
            await Assert.That(message.ClassList).DoesNotContain("text-danger");
        }
    }

    [Test]
    public async Task LoginPageNavigatesOnSuccess()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/login");

        var cut = context.Render<LoginPage>();
        await cut.Find("#login-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#login-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });

        await cut.Find("form").SubmitAsync();

        await Assert.That(new Uri(navigation.Uri).AbsolutePath).IsEqualTo("/");
    }

    [Test]
    [Arguments("", "/")]
    [Arguments("https://evil.example", "/")]
    [Arguments("//evil.example", "/")]
    [Arguments("/\\evil.example", "/")]
    [Arguments("/dashboard", "/dashboard")]
    public async Task LoginPageSanitizesRedirectRoute(string redirectRoute, string expectedPath)
    {
        await using BunitContext context = new();
        var stub = new StubAuthService
        {
            SignInHandler = (_, _) => Task.FromResult(new AuthResult(
                Succeeded: true,
                Message: "Signed in.",
                RedirectRoute: redirectRoute)),
        };
        context.Services.AddScoped<IAuthService>(_ => stub);
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/login");

        var cut = context.Render<LoginPage>();
        await cut.Find("#login-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#login-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });

        await cut.Find("form").SubmitAsync();

        await Assert.That(new Uri(navigation.Uri).AbsolutePath).IsEqualTo(expectedPath);
    }

    [Test]
    public async Task LoginPageShowsErrorAlertOnFailure()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService
        {
            SignInHandler = static (_, _) => Task.FromResult(new AuthResult(
                Succeeded: false,
                Message: "Invalid credentials.",
                RedirectRoute: "/login")),
        };
        context.Services.AddScoped<IAuthService>(_ => stub);
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        var initialUri = navigation.Uri;

        var cut = context.Render<LoginPage>();
        await cut.Find("#login-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#login-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });

        await cut.Find("form").SubmitAsync();

        var alert = cut.Find("[role='alert']");
        await Assert.That(alert.ClassList).Contains("alert-danger");
        await Assert.That(alert.TextContent.Trim()).IsEqualTo("Invalid credentials.");
        await Assert.That(navigation.Uri).IsEqualTo(initialUri);
    }

    [Test]
    public async Task LoginPageIgnoresDuplicateSubmitAndCancelsInFlightRequestOnDispose()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = new TaskCompletionSource<AuthResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observedToken = default;

        var stub = new StubAuthService
        {
            SignInHandler = async (_, ct) =>
            {
                observedToken = ct;
                started.TrySetResult();
                return await completion.Task.WaitAsync(ct);
            },
        };

        await using (BunitContext context = new())
        {
            context.Services.AddScoped<IAuthService>(_ => stub);

            var cut = context.Render<LoginPage>();
            await cut.Find("#login-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
            await cut.Find("#login-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });

            var firstSubmit = cut.Find("form").SubmitAsync();
            await started.Task;
            var secondSubmit = cut.Find("form").SubmitAsync();

            await Assert.That(stub.SignInCalls).IsEqualTo(1);
            await Assert.That(observedToken.CanBeCanceled).IsTrue();

            await context.DisposeComponentsAsync();
            await Assert.That(observedToken.IsCancellationRequested).IsTrue();

            await Task.WhenAll(firstSubmit, secondSubmit);
        }
    }

    [Test]
    public async Task RegisterPageShowsValidationMessagesWhenInvalid()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService();
        context.Services.AddScoped<IAuthService>(_ => stub);

        var cut = context.Render<RegisterPage>();

        await cut.Find("form").SubmitAsync();

        await Assert.That(stub.RegisterCalls).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Email address is required.");
        await Assert.That(cut.Markup).Contains("Username is required.");
        await Assert.That(cut.Markup).Contains("Password is required.");
        await Assert.That(cut.Markup).Contains("You must accept the terms and conditions.");
        var messages = cut.FindAll(".validation-message");
        await Assert.That(messages.Count).IsEqualTo(4);
        foreach (var message in messages)
        {
            await Assert.That(message.ClassList).DoesNotContain("text-danger");
        }
    }

    [Test]
    public async Task RegisterPageNavigatesOnSuccess()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/register");

        var cut = context.Render<RegisterPage>();
        await cut.Find("#register-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#register-username").ChangeAsync(new ChangeEventArgs { Value = "admin" });
        await cut.Find("#register-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });
        await cut.Find("#register-terms").ChangeAsync(new ChangeEventArgs { Value = true });

        await cut.Find("form").SubmitAsync();

        await Assert.That(new Uri(navigation.Uri).AbsolutePath).IsEqualTo("/");
    }

    [Test]
    [Arguments("", "/")]
    [Arguments("https://evil.example", "/")]
    [Arguments("//evil.example", "/")]
    [Arguments("/\\evil.example", "/")]
    [Arguments("/dashboard", "/dashboard")]
    public async Task RegisterPageSanitizesRedirectRoute(string redirectRoute, string expectedPath)
    {
        await using BunitContext context = new();
        var stub = new StubAuthService
        {
            RegisterHandler = (_, _) => Task.FromResult(new AuthResult(
                Succeeded: true,
                Message: "Registered.",
                RedirectRoute: redirectRoute)),
        };
        context.Services.AddScoped<IAuthService>(_ => stub);
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/register");

        var cut = context.Render<RegisterPage>();
        await cut.Find("#register-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#register-username").ChangeAsync(new ChangeEventArgs { Value = "admin" });
        await cut.Find("#register-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });
        await cut.Find("#register-terms").ChangeAsync(new ChangeEventArgs { Value = true });

        await cut.Find("form").SubmitAsync();

        await Assert.That(new Uri(navigation.Uri).AbsolutePath).IsEqualTo(expectedPath);
    }

    [Test]
    public async Task RegisterPageShowsErrorAlertOnFailure()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService
        {
            RegisterHandler = static (_, _) => Task.FromResult(new AuthResult(
                Succeeded: false,
                Message: "Email already registered.",
                RedirectRoute: "/register")),
        };
        context.Services.AddScoped<IAuthService>(_ => stub);
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        var initialUri = navigation.Uri;

        var cut = context.Render<RegisterPage>();
        await cut.Find("#register-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });
        await cut.Find("#register-username").ChangeAsync(new ChangeEventArgs { Value = "admin" });
        await cut.Find("#register-password").ChangeAsync(new ChangeEventArgs { Value = "Password123!" });
        await cut.Find("#register-terms").ChangeAsync(new ChangeEventArgs { Value = true });

        await cut.Find("form").SubmitAsync();

        var alert = cut.Find("[role='alert']");
        await Assert.That(alert.ClassList).Contains("alert-danger");
        await Assert.That(alert.TextContent.Trim()).IsEqualTo("Email already registered.");
        await Assert.That(navigation.Uri).IsEqualTo(initialUri);
    }

    [Test]
    public async Task ForgotPasswordPageShowsStatusOnSuccess()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IAuthService, MockAuthService>();

        var cut = context.Render<ForgotPasswordPage>();
        await cut.Find("#forgot-email").ChangeAsync(new ChangeEventArgs { Value = "admin@dashstack.io" });

        await cut.Find("form").SubmitAsync();

        var status = cut.Find("[role='status']");
        await Assert.That(status.ClassList).Contains("alert-success");
        await Assert.That(status.TextContent.Trim()).IsEqualTo("Password reset link sent.");
    }

    [Test]
    public async Task ForgotPasswordPageShowsErrorAlertOnFailure()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService
        {
            ResetHandler = static (_, _) => Task.FromResult(new AuthResult(
                Succeeded: false,
                Message: "Account not found.",
                RedirectRoute: "/forgot-password")),
        };
        context.Services.AddScoped<IAuthService>(_ => stub);

        var cut = context.Render<ForgotPasswordPage>();
        await cut.Find("#forgot-email").ChangeAsync(new ChangeEventArgs { Value = "missing@dashstack.io" });

        await cut.Find("form").SubmitAsync();

        var alert = cut.Find("[role='alert']");
        await Assert.That(alert.ClassList).Contains("alert-danger");
        await Assert.That(alert.TextContent.Trim()).IsEqualTo("Account not found.");
        await Assert.That(cut.FindAll("[role='status']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task ForgotPasswordPageShowsValidationMessageWhenInvalid()
    {
        await using BunitContext context = new();
        var stub = new StubAuthService();
        context.Services.AddScoped<IAuthService>(_ => stub);

        var cut = context.Render<ForgotPasswordPage>();
        await cut.Find("#forgot-email").ChangeAsync(new ChangeEventArgs { Value = "not-an-email" });

        await cut.Find("form").SubmitAsync();

        await Assert.That(stub.ResetCalls).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Enter a valid email address.");
        var message = cut.Find(".validation-message");
        await Assert.That(message.ClassList).DoesNotContain("text-danger");
    }

    private sealed class StubAuthService : IAuthService
    {
        public int SignInCalls { get; private set; }
        public int RegisterCalls { get; private set; }
        public int ResetCalls { get; private set; }

        public Func<LoginRequest, CancellationToken, Task<AuthResult>>? SignInHandler { get; set; }
        public Func<RegisterRequest, CancellationToken, Task<AuthResult>>? RegisterHandler { get; set; }
        public Func<ForgotPasswordRequest, CancellationToken, Task<AuthResult>>? ResetHandler { get; set; }

        public Task<AuthResult> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            SignInCalls++;
            return SignInHandler is not null
                ? SignInHandler(request, cancellationToken)
                : Task.FromResult(new AuthResult(Succeeded: true, Message: "Signed in.", RedirectRoute: "/"));
        }

        public Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            RegisterCalls++;
            return RegisterHandler is not null
                ? RegisterHandler(request, cancellationToken)
                : Task.FromResult(new AuthResult(Succeeded: true, Message: "Registered.", RedirectRoute: "/"));
        }

        public Task<AuthResult> RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
        {
            ResetCalls++;
            return ResetHandler is not null
                ? ResetHandler(request, cancellationToken)
                : Task.FromResult(new AuthResult(Succeeded: true, Message: "Reset sent.", RedirectRoute: "/forgot-password"));
        }
    }
}
