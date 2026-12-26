using System.Globalization;
using System.Net;
using Hydra.Kernel;

namespace Hydra.Infrastructure.Notification.Email.Service
{
    /// <summary>
    /// Single branded HTML shell for all outbound emails (storefront palette + logo).
    /// </summary>
    public static class EmailLayoutTemplate
    {
        public const string MarkerAttribute = "data-shop-email-layout";

        // Storefront / ecommerce palette (globals.css)
        private const string Bg = "#F0F9FF";
        private const string Card = "#FFFFFF";
        private const string Border = "#DBEAFE";
        private const string TextPrimary = "#0F2B7C";
        private const string TextSecondary = "#334155";
        private const string TextMuted = "#94A3B8";
        private const string Primary = "#2563EB";
        private const string Teal = "#00A99D";
        private const string Amber = "#FFD600";
        private const string Purple = "#b263da";
        private const string Rose = "#E91E63";

        public static bool IsAlreadyWrapped(string? html) =>
            !string.IsNullOrEmpty(html) &&
            html.Contains(MarkerAttribute, StringComparison.OrdinalIgnoreCase);

        public static string Wrap(string? bodyHtml, string? subject, string frontBaseUrl, string? footerRights = null)
        {
            var baseUrl = (frontBaseUrl ?? $"https://{DefaultSetting.SHOP_DOMAIN}").TrimEnd('/');
            var logoUrl = $"{baseUrl}/images/clothshop.png";
            var brand = WebUtility.HtmlEncode(DefaultSetting.SHOP_NAME_EN);
            var domain = WebUtility.HtmlEncode(DefaultSetting.SHOP_DOMAIN);
            var year = DateTime.UtcNow.Year;
            var title = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(subject) ? DefaultSetting.SHOP_NAME_EN : subject);
            var culture = CultureInfo.CurrentUICulture;
            var lang = string.IsNullOrWhiteSpace(culture.TwoLetterISOLanguageName)
                ? "en"
                : culture.TwoLetterISOLanguageName;
            var rtl = culture.TextInfo.IsRightToLeft;
            var dir = rtl ? "rtl" : "ltr";
            var align = rtl ? "right" : "left";
            var rights = WebUtility.HtmlEncode(
                string.IsNullOrWhiteSpace(footerRights) ? "All rights reserved." : footerRights);
            var inner = string.IsNullOrWhiteSpace(bodyHtml)
                ? "<p style=\"margin:0;color:#334155\">&nbsp;</p>"
                : bodyHtml;

            return $$"""
                <!DOCTYPE html>
                <html lang="{{lang}}" dir="{{dir}}">
                <head>
                  <meta charset="utf-8" />
                  <meta name="viewport" content="width=device-width, initial-scale=1" />
                  <title>{{title}}</title>
                </head>
                <body style="margin:0;padding:0;background:{{Bg}};-webkit-text-size-adjust:100%;">
                  <div {{MarkerAttribute}}="1" style="display:none;max-height:0;overflow:hidden;mso-hide:all;">&nbsp;</div>
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:{{Bg}};margin:0;padding:0;">
                    <tr>
                      <td align="center" style="padding:32px 16px;">
                        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:600px;background:{{Card}};border:1px solid {{Border}};border-radius:16px;overflow:hidden;">
                          <tr>
                            <td style="padding:0;line-height:0;font-size:0;">
                              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                                <tr>
                                  <td width="25%" style="height:6px;background:{{Primary}};"></td>
                                  <td width="25%" style="height:6px;background:{{Teal}};"></td>
                                  <td width="25%" style="height:6px;background:{{Amber}};"></td>
                                  <td width="25%" style="height:6px;background:{{Rose}};"></td>
                                </tr>
                              </table>
                            </td>
                          </tr>
                          <tr>
                            <td align="center" style="padding:28px 28px 8px;">
                              <a href="{{baseUrl}}" target="_blank" rel="noopener" style="text-decoration:none;">
                                <img src="{{logoUrl}}" alt="{{brand}}" width="200" style="display:block;width:200px;max-width:70%;height:auto;border:0;" />
                              </a>
                            </td>
                          </tr>
                          <tr>
                            <td style="padding:8px 28px 0;font-family:Segoe UI,Tahoma,Arial,sans-serif;text-align:{{align}};">
                              <h1 style="margin:0 0 16px;font-size:20px;line-height:1.35;font-weight:700;color:{{TextPrimary}};">{{title}}</h1>
                            </td>
                          </tr>
                          <tr>
                            <td style="padding:0 28px 28px;font-family:Segoe UI,Tahoma,Arial,sans-serif;font-size:15px;line-height:1.6;color:{{TextSecondary}};text-align:{{align}};">
                              {{inner}}
                            </td>
                          </tr>
                          <tr>
                            <td style="padding:0 28px 8px;">
                              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                                <tr>
                                  <td style="height:1px;background:{{Border}};font-size:0;line-height:0;">&nbsp;</td>
                                </tr>
                              </table>
                            </td>
                          </tr>
                          <tr>
                            <td align="center" style="padding:16px 28px 28px;font-family:Segoe UI,Tahoma,Arial,sans-serif;font-size:12px;line-height:1.5;color:{{TextMuted}};">
                              <p style="margin:0 0 6px;">
                                <a href="{{baseUrl}}" style="color:{{Primary}};text-decoration:none;font-weight:600;">{{domain}}</a>
                              </p>
                              <p style="margin:0;">&copy; {{year}} {{brand}}. {{rights}}</p>
                            </td>
                          </tr>
                          <tr>
                            <td style="padding:0;line-height:0;font-size:0;">
                              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                                <tr>
                                  <td width="25%" style="height:4px;background:{{Purple}};"></td>
                                  <td width="25%" style="height:4px;background:{{Amber}};"></td>
                                  <td width="25%" style="height:4px;background:{{Teal}};"></td>
                                  <td width="25%" style="height:4px;background:{{Primary}};"></td>
                                </tr>
                              </table>
                            </td>
                          </tr>
                        </table>
                      </td>
                    </tr>
                  </table>
                </body>
                </html>
                """;
        }
    }
}
