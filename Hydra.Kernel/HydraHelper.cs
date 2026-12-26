
using Hydra.Kernel.Constants;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Http;
using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using SkiaSharp;
using System.IO;

namespace Hydra.Kernel
{
    public static class HydraHelper
    {
        public static Assembly[] GetAssemblies(Func<string, bool> func, SearchOption searchOption = SearchOption.TopDirectoryOnly)
        {
            var assemblies = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "*.dll",
                searchOption)
                .Where(x => func(Path.GetFileName(x)))
                .Select(x => Assembly.LoadFrom(x));

            return assemblies.ToArray();
        }
        public static string GetCurrentDomain(HttpContext context)
        {
            return $"{context.Request.Scheme}://{context.Request.Host.Value}/"; ;
        }
        public static string GetApplicationDirectory()
        {
            return Directory.GetCurrentDirectory();
        }
        public static string GetAvatarDirectory()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "images", "avatar");
        }
        public static string GetProductDirectory()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "images", "product");
        }
        public static string GetUploadsDirectory()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "uploads");
        }
        public static void DirectorySearch(string dir)
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                Console.WriteLine(Path.GetFileName(f));
            }
            foreach (string d in Directory.GetDirectories(dir))
            {
                Console.WriteLine(Path.GetFileName(d));
                DirectorySearch(d);
            }
        }
        public static FileModel Base64FileToBytes(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                throw new ArgumentNullException(nameof(input));
            }

            Console.WriteLine("[SaveAvatarFile] : avatarFile not null");
            int indexOfSemiColon = input.IndexOf(";", StringComparison.OrdinalIgnoreCase);
            Console.WriteLine($"[indexOfSemiColon] : {indexOfSemiColon}");

            string dataLabel = input.Substring(0, indexOfSemiColon);

            string contentType = dataLabel.Split(':').Last();

            Console.WriteLine($"[contentType] : {contentType}");
            var startIndex = input.IndexOf("base64,", StringComparison.OrdinalIgnoreCase) + 7;

            Console.WriteLine($"[startIndex] : {startIndex}");
            var fileContents = input.Substring(startIndex);

            Console.WriteLine($"[fileContents] : {fileContents}");
            var bytes = Convert.FromBase64String(fileContents);

            Console.WriteLine($"[bytes.Length] : {bytes.Length}");

            return new FileModel()
            {
                ContentType = contentType,
                FileBytes = bytes
            };
        }

        public static int GetUserId(this ClaimsPrincipal userPrincipal)
        {
            var userId = userPrincipal.FindFirst(CustomClaimTypes.Identity).Value;
            if (userId is null)
            {
                throw new Exception("USER DOES NOT LOGINED!");
            }
            return int.Parse(userId);
        }

        public static string GetEmail(this ClaimsPrincipal userPrincipal)
        {
            var email = userPrincipal.FindFirst(ClaimTypes.Email).Value;
            if (string.IsNullOrEmpty(email))
            {
                throw new Exception("USER DOES NOT LOGINED!");
            }
            return email;
        }
        public static string GetName(this ClaimsPrincipal userPrincipal)
        {
            var name = userPrincipal.FindFirst(ClaimTypes.Name).Value;
            if (string.IsNullOrEmpty(name))
            {
                throw new Exception("USER DOES NOT LOGINED!");
            }
            return name;
        }
        public static string GetIdentityName(this ClaimsPrincipal userPrincipal)
        {
            var identityName = userPrincipal.Identity.Name;
            if (identityName is null)
            {
                throw new Exception("USER DOES NOT LOGINED!");
            }
            return identityName;
        }
        public static DateTime? GetExpiration(this ClaimsPrincipal userPrincipal)
        {
            return DateTimeOffset.FromUnixTimeSeconds(long.Parse(userPrincipal.FindFirst(CustomClaimTypes.Expiration).Value)).DateTime;
        }

        /// <summary>
        /// remove html from text
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static string SanitizeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            var withoutHtml = Regex.Replace(text, "<.*?>", string.Empty);
            return System.Net.WebUtility.HtmlDecode(withoutHtml).Trim();
        }

        /// <summary>
        /// Returns true when <paramref name="value"/> is longer than <paramref name="maxLength"/>.
        /// Null/empty values are treated as within limit.
        /// </summary>
        public static bool ExceedsMaxLength(string? value, int maxLength)
        {
            return !string.IsNullOrEmpty(value) && value.Length > maxLength;
        }
        /// <summary>
        /// convert 35.2546522 to 35.25
        /// </summary>
        /// <param name="decimals"></param>
        /// <returns></returns>
        public static string ToFixed(this decimal decimals)
        {
            return decimals.ToString("N2");
        }

        /// <summary>
        /// Writes a JPEG thumbnail that fits inside maxWidth x maxHeight. Images are never upscaled.
        /// When <paramref name="onlyIfSmaller"/> is true, nothing is written if the source already fits
        /// or the encoded thumbnail would not be smaller than the source file.
        /// </summary>
        /// <returns>True when a thumbnail file was written.</returns>
        public static bool SaveThumbnail(string sourcePath, string outputPath, int maxWidth, int maxHeight, int quality = 75, bool onlyIfSmaller = true)
        {
            // Read fully so sourcePath and outputPath may be the same file.
            var sourceBytes = File.ReadAllBytes(sourcePath);
            using var sourceData = SKData.CreateCopy(sourceBytes);
            using var codec = SKCodec.Create(sourceData);
            if (codec == null)
                return false;

            using var source = SKBitmap.Decode(codec);
            if (source == null)
                return false;

            var origin = codec.EncodedOrigin;
            var swapsAxes = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var orientedWidth = swapsAxes ? source.Height : source.Width;
            var orientedHeight = swapsAxes ? source.Width : source.Height;

            var fitsInside = orientedWidth <= maxWidth && orientedHeight <= maxHeight;
            if (fitsInside && onlyIfSmaller)
                return false;

            var (width, height) = fitsInside
                ? (orientedWidth, orientedHeight)
                : FitInside(orientedWidth, orientedHeight, maxWidth, maxHeight);

            using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (surface == null)
                return false;

            var canvas = surface.Canvas;
            // JPEG has no alpha channel; flatten transparency onto white instead of black.
            canvas.Clear(SKColors.White);
            canvas.Scale((float)width / orientedWidth, (float)height / orientedHeight);
            ApplyOrientation(canvas, origin, source.Width, source.Height);

            using var sourceImage = SKImage.FromBitmap(source);
            canvas.DrawImage(sourceImage, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            canvas.Flush();

            using var thumbnail = surface.Snapshot();
            using var encoded = thumbnail.Encode(SKEncodedImageFormat.Jpeg, Math.Clamp(quality, 1, 100));
            if (encoded == null)
                return false;

            if (onlyIfSmaller && encoded.Size >= sourceBytes.Length)
                return false;

            using var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            encoded.SaveTo(output);
            return true;
        }

        private static void ApplyOrientation(SKCanvas canvas, SKEncodedOrigin origin, int sourceWidth, int sourceHeight)
        {
            switch (origin)
            {
                case SKEncodedOrigin.TopRight:
                    canvas.Translate(sourceWidth, 0);
                    canvas.Scale(-1, 1);
                    break;
                case SKEncodedOrigin.BottomRight:
                    canvas.Translate(sourceWidth, sourceHeight);
                    canvas.RotateDegrees(180);
                    break;
                case SKEncodedOrigin.BottomLeft:
                    canvas.Translate(0, sourceHeight);
                    canvas.Scale(1, -1);
                    break;
                case SKEncodedOrigin.LeftTop:
                    canvas.RotateDegrees(90);
                    canvas.Scale(1, -1);
                    break;
                case SKEncodedOrigin.RightTop:
                    canvas.Translate(sourceHeight, 0);
                    canvas.RotateDegrees(90);
                    break;
                case SKEncodedOrigin.RightBottom:
                    canvas.Translate(sourceHeight, sourceWidth);
                    canvas.RotateDegrees(90);
                    canvas.Scale(-1, 1);
                    break;
                case SKEncodedOrigin.LeftBottom:
                    canvas.Translate(0, sourceWidth);
                    canvas.RotateDegrees(270);
                    break;
            }
        }

        private static (int W, int H) FitInside(int srcW, int srcH, int maxW, int maxH)
        {
            float ratio = Math.Min((float)maxW / srcW, (float)maxH / srcH);
            return ((int)Math.Round(srcW * ratio), (int)Math.Round(srcH * ratio));
        }

        /// <summary>
        /// Builds a URL-friendly slug: lowercase ASCII letters, Unicode letters kept,
        /// whitespace/underscores collapsed to hyphens, unsafe characters stripped. Max 100 chars.
        /// </summary>
        public static string Slugify(string? input, int maxLength = 100)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            var normalized = input.Trim().ToLowerInvariant().Replace('_', ' ');
            var sb = new System.Text.StringBuilder(normalized.Length);
            var lastWasHyphen = false;

            foreach (var ch in normalized)
            {
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(ch);
                    lastWasHyphen = false;
                }
                else if (ch == ' ' || ch == '-')
                {
                    if (!lastWasHyphen && sb.Length > 0)
                    {
                        sb.Append('-');
                        lastWasHyphen = true;
                    }
                }
            }

            var slug = sb.ToString().Trim('-');
            if (slug.Length > maxLength)
                slug = slug[..maxLength].TrimEnd('-');

            return slug;
        }
    }
}
