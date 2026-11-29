#nullable enable

using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace DemoCrm.Services;

public sealed class OtpService : IOtpService
{
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);
    private const int MaxVerificationAttempts = 5;

    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OtpService> _logger;

    public OtpService(IMemoryCache cache, IConfiguration configuration, ILogger<OtpService> logger)
    {
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task GenerateAndSendRegistrationOtpAsync(string applicantEmail, string applicantName, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(applicantEmail);
        var code = RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString();
        var cacheKey = GetCacheKey(normalizedEmail);

        _cache.Set(cacheKey, new OtpEntry(code, MaxVerificationAttempts), OtpLifetime);

        var approverEmail = _configuration["Registration:ApproverEmail"]?.Trim();
        if (string.IsNullOrWhiteSpace(approverEmail))
        {
            throw new InvalidOperationException("Registration:ApproverEmail is not configured.");
        }

        var smtpUsername = _configuration["Registration:SmtpUsername"]?.Trim();
        if (string.IsNullOrWhiteSpace(smtpUsername))
        {
            _logger.LogWarning(
                "SMTP is not configured. Registration OTP for {ApplicantName} <{ApplicantEmail}> is: {OtpCode}",
                applicantName,
                normalizedEmail,
                code);
            return;
        }

        var smtpHost = _configuration["Registration:SmtpHost"]?.Trim();
        var smtpPortValue = _configuration["Registration:SmtpPort"];
        var smtpPassword = _configuration["Registration:SmtpPassword"] ?? string.Empty;
        var fromEmail = _configuration["Registration:FromEmail"]?.Trim();

        if (string.IsNullOrWhiteSpace(smtpHost) || !int.TryParse(smtpPortValue, out var smtpPort))
        {
            throw new InvalidOperationException("Registration SMTP host/port is not configured correctly.");
        }

        if (string.IsNullOrWhiteSpace(fromEmail))
        {
            fromEmail = smtpUsername;
        }

        var subject = "Demo CRM registration approval OTP";
        var body =
            $"A new Demo CRM account registration requires your approval.{Environment.NewLine}{Environment.NewLine}" +
            $"Applicant name: {applicantName}{Environment.NewLine}" +
            $"Applicant email: {normalizedEmail}{Environment.NewLine}{Environment.NewLine}" +
            $"One-time approval code: {code}{Environment.NewLine}" +
            $"This code expires in 10 minutes and can be verified up to {MaxVerificationAttempts} times.{Environment.NewLine}{Environment.NewLine}" +
            "If you did not expect this request, you can ignore this email.";

        using var message = new MailMessage(fromEmail, approverEmail, subject, body);
#pragma warning disable SYSLIB0014 // SmtpClient is obsolete but required by the registration OTP spec.
        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(smtpUsername, smtpPassword),
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        await client.SendMailAsync(message, cancellationToken);
#pragma warning restore SYSLIB0014
    }

    public bool VerifyAndConsumeOtp(string applicantEmail, string code)
    {
        var normalizedEmail = NormalizeEmail(applicantEmail);
        var cacheKey = GetCacheKey(normalizedEmail);

        if (!_cache.TryGetValue<OtpEntry>(cacheKey, out var entry) || entry is null)
        {
            return false;
        }

        var submittedCode = code?.Trim() ?? string.Empty;
        if (string.Equals(entry.Code, submittedCode, StringComparison.Ordinal))
        {
            _cache.Remove(cacheKey);
            return true;
        }

        var remainingAttempts = entry.RemainingAttempts - 1;
        if (remainingAttempts <= 0)
        {
            _cache.Remove(cacheKey);
            return false;
        }

        _cache.Set(cacheKey, entry with { RemainingAttempts = remainingAttempts }, OtpLifetime);
        return false;
    }

    private static string GetCacheKey(string normalizedEmail) => $"registration-otp:{normalizedEmail}";

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private sealed record OtpEntry(string Code, int RemainingAttempts);
}
