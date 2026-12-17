namespace Fitness.Core.Interfaces
{
    public interface IEmailService
    {
        (bool Success, string Message) SendEmail(string to, string subject, string body, bool isHtml = false);
    }
}
