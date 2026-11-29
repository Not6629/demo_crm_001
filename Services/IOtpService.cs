#nullable enable

namespace DemoCrm.Services;

public interface IOtpService
{
    Task GenerateAndSendRegistrationOtpAsync(string applicantEmail, string applicantName, CancellationToken cancellationToken = default);

    bool VerifyAndConsumeOtp(string applicantEmail, string code);
}
