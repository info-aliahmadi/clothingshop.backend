using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Models;
using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Kernel.GeneralModels;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Infrastructure.Notification.Email.Service
{
    public class EmailService : IEmailService
    {
        private readonly IEmailSetting _emailSetting;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public EmailService(IEmailSetting emailSetting,
            IConfiguration configuration,
            ILogger<EmailService> logger,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _emailSetting = emailSetting;
            _configuration = configuration;
            _logger = logger;
        }
        public bool IsEnabled()
        {
            return _emailSetting.IsEnabled;
        }

        public List<EmailMessage> ReceiveEmail()
        {
            using (var client = new ImapClient())
            {
                try
                {

                    client.Connect(_emailSetting.ImapServer, _emailSetting.ImapPort, SecureSocketOptions.SslOnConnect);
                    // Authenticate with the server
                    client.Authenticate(_emailSetting.ImapUsername, _emailSetting.ImapPassword);

                    // Select the INBOX folder
                    client.Inbox.Open(FolderAccess.ReadWrite);

                    List<EmailMessage> emails = new List<EmailMessage>();

                    // Search for unread messages
                    foreach (var uid in client.Inbox.Search(SearchQuery.All))
                    {
                        var message = client.Inbox.GetMessage(uid);

                        _logger.LogWarning("[EMAIL]: Subject : <<<<" + message.Subject + ">>>> HtmlBody:<<<<" + message.HtmlBody + ">>>> message.TextBody : <<<<" + message.TextBody + ">>>>");
                        var emailMessage = new EmailMessage
                        {
                            UID = uid.ToString(),
                            Subject = message.Subject,
                            Date = message.Date.UtcDateTime,
                            Content = !string.IsNullOrEmpty(message.HtmlBody) ? message.HtmlBody : message.TextBody,
                            FromAddresses = message.From.Mailboxes.Select(x => new EmailAddress { Address = x.Address, Name = x.Name }).ToList(),
                            ToAddresses = message.To.Mailboxes.Select(x => new EmailAddress { Address = x.Address, Name = x.Name }).ToList(),
                            Attachments = message.Attachments.ToList()
                        };
                        emails.Add(emailMessage);

                        client.Inbox.AddFlags(uid, MessageFlags.Seen, true);
                    }

                    // Disconnect from the server
                    client.Disconnect(true);
                    _logger.LogWarning("[EMAIL]: Disconnect");

                    return emails;
                }
                catch (Exception e)
                {
                    string inform = "Load Emails : " + e.Message + " | " + e.InnerException.Message;
                    _logger.LogWarning(inform);
                    throw;
                }

            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="emailMessage"></param>
        public Result<bool> Send(EmailMessage emailMessage)
        {
            var result = new Result<bool>();
            try
            {

                var message = new MimeMessage();
                message.To.AddRange(emailMessage.ToAddresses.Select(x => new MailboxAddress(x.Name, x.Address)));

                var fromAddresses = emailMessage.FromAddresses;
                if (fromAddresses == null || fromAddresses.Count == 0)
                {
                    if (string.IsNullOrWhiteSpace(_emailSetting.SmtpUsername))
                    {
                        result.Status = ResultStatusEnum.Failed;
                        result.Message = _sharedlocalizer["NoSenderSpecified"];
                        result.Errors.Add(new Error { Description = _sharedlocalizer["SmtpUsernameNotConfigured"] });
                        return result;
                    }

                    fromAddresses =
                    [
                        new EmailAddress
                        {
                            Address = _emailSetting.SmtpUsername,
                            Name = _emailSetting.SmtpUsername
                        }
                    ];
                }

                message.From.AddRange(fromAddresses.Select(x => new MailboxAddress(x.Name, x.Address)));

                message.Subject = emailMessage.Subject;

                message.Date = emailMessage.Date;

                _logger.LogWarning("[SEND EMAIL]: message.Date");

                var frontUrl = (_configuration["CoreOrigin:Url"] ?? "https://kidytoy.ir").TrimEnd('/');
                var htmlBody = emailMessage.Content;
                if (!EmailLayoutTemplate.IsAlreadyWrapped(htmlBody))
                {
                    htmlBody = EmailLayoutTemplate.Wrap(
                        htmlBody,
                        emailMessage.Subject,
                        frontUrl,
                        _sharedlocalizer["EmailFooterRights"].Value);
                }

                //We will say we are sending HTML. But there are options for plaintext etc. 
                var builder = new BodyBuilder
                {
                    HtmlBody = htmlBody
                };

                foreach (var attachmentPath in emailMessage.AttachmentPaths)
                {
                    builder.Attachments.Add(attachmentPath);
                    _logger.LogWarning("[SEND EMAIL]: attachmented");
                }

                message.Body = builder.ToMessageBody();
                _logger.LogWarning("[SEND EMAIL]: ToMessageBody");

                //Be careful that the SmtpClient class is the one from Mailkit not the framework!
                using (var emailClient = new SmtpClient())
                {
                    //The last parameter here is to use SSL (Which you should!)
                    emailClient.Connect(_emailSetting.SmtpServer, _emailSetting.SmtpPort, SecureSocketOptions.StartTls);

                    _logger.LogWarning("[SEND EMAIL]: emailClient.Connected");
                    //Remove any OAuth functionality as we won't be using it. 
                    //emailClient.AuthenticationMechanisms.Remove("XOAUTH2");

                    emailClient.Authenticate(_emailSetting.SmtpUsername, _emailSetting.SmtpPassword);
                    _logger.LogWarning("[SEND EMAIL]: emailClient.Authenticate");

                    emailClient.Send(message);
                    _logger.LogWarning("[SEND EMAIL]: emailClient.Send");

                    emailClient.Disconnect(true);

                    _logger.LogWarning("[SEND EMAIL]: emailClient.Disconnect");
                }
                return result;

            }
            catch (Exception ex)
            {
                _logger.LogWarning("[SEND EMAIL]: [ERROR]:" + ex.Message + " | " + ex.InnerException);
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                result.Errors.Add(new Error() { Description = ex.Message });
                return result;
            }
        }
    }
}
