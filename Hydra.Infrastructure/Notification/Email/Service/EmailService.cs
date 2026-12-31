using Hydra.Kernel.Setting.Interface;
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
        private readonly ISmtpSettingService _smtp;
        private readonly IImapSettingService _imap;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        private readonly IShopSettingService _shop;

        public EmailService(IShopSettingService shop, ISmtpSettingService smtp, IImapSettingService imap,
            IConfiguration configuration,
            ILogger<EmailService> logger,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _shop = shop;
            _smtp = smtp;
            _imap = imap;
            _configuration = configuration;
            _logger = logger;
        }
        public bool IsEnabled()
        {
            return _smtp.Current.IsEnabled;
        }

        public List<EmailMessage> ReceiveEmail()
        {
            var incoming = _imap.Current;
            if (!incoming.IsEnabled) return [];
            using (var client = new ImapClient())
            {
                try
                {

                    client.Connect(incoming.Server, incoming.Port, Enum.Parse<SecureSocketOptions>(incoming.Security));
                    // Authenticate with the server
                    client.Authenticate(incoming.Username, incoming.Password);

                    // Select the INBOX folder
                    client.Inbox.Open(FolderAccess.ReadWrite);

                    List<EmailMessage> emails = new List<EmailMessage>();

                    // Search for unread messages
                    foreach (var uid in client.Inbox.Search(SearchQuery.All))
                    {
                        var message = client.Inbox.GetMessage(uid);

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
                catch (Exception)
                {
                    _logger.LogWarning("IMAP retrieval failed");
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
            // One consistent snapshot per delivery, including background jobs.
            var outgoing = _smtp.Current;
            if (!outgoing.IsEnabled)
                return new Result<bool> { Status = ResultStatusEnum.Failed, Message = _sharedlocalizer["NotificationDisabled"] };
            var result = new Result<bool>();
            try
            {

                var message = new MimeMessage();
                message.To.AddRange(emailMessage.ToAddresses.Select(x => new MailboxAddress(x.Name, x.Address)));

                var fromAddresses = emailMessage.FromAddresses;
                if (fromAddresses == null || fromAddresses.Count == 0)
                {
                    if (string.IsNullOrWhiteSpace(outgoing.Username))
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
                            Address = outgoing.Username,
                            Name = outgoing.Username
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
                        _shop.Current, htmlBody,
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
                    emailClient.Connect(outgoing.Server, outgoing.Port, Enum.Parse<SecureSocketOptions>(outgoing.Security));

                    _logger.LogWarning("[SEND EMAIL]: emailClient.Connected");
                    //Remove any OAuth functionality as we won't be using it. 
                    //emailClient.AuthenticationMechanisms.Remove("XOAUTH2");

                    emailClient.Authenticate(outgoing.Username, outgoing.Password);
                    _logger.LogWarning("[SEND EMAIL]: emailClient.Authenticate");

                    emailClient.Send(message);
                    _logger.LogWarning("[SEND EMAIL]: emailClient.Send");

                    emailClient.Disconnect(true);

                    _logger.LogWarning("[SEND EMAIL]: emailClient.Disconnect");
                }
                return result;

            }
            catch (Exception)
            {
                _logger.LogWarning("SMTP delivery failed");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = _sharedlocalizer["SmtpOperationFailed"];
                return result;
            }
        }
    }
}
