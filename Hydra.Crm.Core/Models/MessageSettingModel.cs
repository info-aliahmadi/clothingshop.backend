namespace Hydra.Crm.Core.Models
{
    public class MessageSettingModel
    {
        public int[] RecipientIdsForContactMessage { get; set; } = Array.Empty<int>();

        public int[] RecipientIdsForRequestMessage { get; set; } = Array.Empty<int>();

        /// <summary>
        /// When true, send email alerts for contact / support / conversation messages.
        /// </summary>
        public bool EnableEmailNotification { get; set; }

        /// <summary>
        /// When true, send email alerts when an order is paid.
        /// </summary>
        public bool NotifyOnPaidOrder { get; set; }

        /// <summary>
        /// When true, send email alerts when a customer registers.
        /// </summary>
        public bool NotifyOnNewCustomer { get; set; }

        /// <summary>
        /// When true, send email alerts when new inbox emails are loaded.
        /// </summary>
        public bool NotifyOnNewEmail { get; set; }

        /// <summary>
        /// Free-form list of emails that receive notification messages.
        /// </summary>
        public string[] NotificationEmails { get; set; } = Array.Empty<string>();

        /// <summary>
        /// When true, send SMS alerts for contact / support / conversation messages.
        /// </summary>
        public bool EnableSmsNotification { get; set; }

        /// <summary>
        /// When true, send SMS alerts when an order is paid.
        /// </summary>
        public bool NotifySmsOnPaidOrder { get; set; }

        /// <summary>
        /// When true, send SMS alerts when a customer registers.
        /// </summary>
        public bool NotifySmsOnNewCustomer { get; set; }

        /// <summary>
        /// When true, send SMS alerts when new inbox emails are loaded.
        /// </summary>
        public bool NotifySmsOnNewEmail { get; set; }

        /// <summary>
        /// Free-form list of phone numbers that receive SMS notification messages.
        /// </summary>
        public string[] NotificationPhones { get; set; } = Array.Empty<string>();

        /// <summary>
        /// When true, send browser push alerts to subscribed admins/customers.
        /// </summary>
        public bool EnablePushNotification { get; set; }
    }
}
