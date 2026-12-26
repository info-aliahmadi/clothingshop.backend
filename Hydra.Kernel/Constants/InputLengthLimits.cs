namespace Hydra.Kernel.Constants
{
    /// <summary>
    /// Canonical max lengths for public/storefront inputs.
    /// Keep in sync with clothingshop.frontend <c>app/(home)/_lib/input-limits.ts</c>.
    /// </summary>
    public static class InputLengthLimits
    {
        public const int SubscribeEmail = 100;
        public const int MessageEmail = 200;
        public const int UserEmail = 256;

        public const int ContactName = 49;
        public const int ContactFamily = 50;
        public const int MessageName = 100;
        public const int MessageSubject = 250;
        public const int MessageContent = 4000;
        public const int MessageKnowing = 100;

        public const int ReviewText = 300;
        public const int ReviewReply = 300;

        public const int UserName = 50;
        public const int Password = 100;
        public const int Phone = 20;
        public const int Search = 100;

        public const int AddressTitle = 80;
        public const int AddressLine = 300;
        public const int AddressCity = 70;
        public const int AddressCounty = 70;
        public const int AddressZip = 30;
        public const int OrderNote = 300;
        public const int CouponCode = 100;
    }
}
