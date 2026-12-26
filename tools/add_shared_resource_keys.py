# -*- coding: utf-8 -*-
from pathlib import Path

keys = {
    "AccessDenied": ("Access denied", "دسترسی مجاز نیست", "تم رفض الوصول"),
    "IdAlreadyExists": ("The Id already exists", "شناسه از قبل وجود دارد", "المعرّف موجود بالفعل"),
    "NameAlreadyExists": ("The name already exists", "نام از قبل وجود دارد", "الاسم موجود بالفعل"),
    "TitleAlreadyExists": ("The title already exists", "عنوان از قبل وجود دارد", "العنوان موجود بالفعل"),
    "KeyAlreadyExists": ("The key already exists", "کلید از قبل وجود دارد", "المفتاح موجود بالفعل"),
    "SubjectAlreadyExists": ("The subject already exists", "موضوع از قبل وجود دارد", "الموضوع موجود بالفعل"),
    "SkuAlreadyExists": ("The SKU already exists", "کد کالا از قبل وجود دارد", "رمز المنتج موجود بالفعل"),
    "TaxRateAlreadyExists": ("The tax rate already exists", "نرخ مالیات از قبل وجود دارد", "معدل الضريبة موجود بالفعل"),
    "FileAlreadyExists": ("The file already exists", "فایل از قبل وجود دارد", "الملف موجود بالفعل"),
    "MenuAlreadyExists": ("The menu already exists", "منو از قبل وجود دارد", "القائمة موجودة بالفعل"),
    "MenuNameAlreadyExists": ("The menu name already exists", "نام منو از قبل وجود دارد", "اسم القائمة موجود بالفعل"),
    "TopicAlreadyExists": ("The topic already exists", "موضوع از قبل وجود دارد", "الموضوع موجود بالفعل"),
    "TopicNameAlreadyExists": ("The topic name already exists", "نام موضوع از قبل وجود دارد", "اسم الموضوع موجود بالفعل"),
    "TagAlreadyExists": ("The tag already exists", "برچسب از قبل وجود دارد", "الوسم موجود بالفعل"),
    "TagNameAlreadyExists": ("The tag name already exists", "نام برچسب از قبل وجود دارد", "اسم الوسم موجود بالفعل"),
    "MessageAlreadyExists": ("The message already exists", "پیام از قبل وجود دارد", "الرسالة موجودة بالفعل"),
    "PermissionAlreadyExists": ("The permission already exists", "مجوز از قبل وجود دارد", "الإذن موجود بالفعل"),
    "PermissionNameAlreadyExists": ("The permission name already exists", "نام مجوز از قبل وجود دارد", "اسم الإذن موجود بالفعل"),
    "RoleAlreadyExists": ("The role already exists", "نقش از قبل وجود دارد", "الدور موجود بالفعل"),
    "RoleNameAlreadyExists": ("The role name already exists", "نام نقش از قبل وجود دارد", "اسم الدور موجود بالفعل"),
    "RolePermissionAlreadyAssigned": ("The role and permission are already assigned", "نقش و مجوز از قبل تخصیص داده شده‌اند", "الدور والإذن معيّنان بالفعل"),
    "UsernameAlreadyExists": ("The username already exists", "نام کاربری از قبل وجود دارد", "اسم المستخدم موجود بالفعل"),
    "PhoneNumberAlreadyExists": ("The phone number already exists", "شماره تلفن از قبل وجود دارد", "رقم الهاتف موجود بالفعل"),
    "EmailAlreadyExists": ("The email already exists", "ایمیل از قبل وجود دارد", "البريد الإلكتروني موجود بالفعل"),
    "CouponCodeAlreadyExists": ("The coupon code already exists", "کد تخفیف از قبل وجود دارد", "رمز القسيمة موجود بالفعل"),
    "ProductNameAlreadyExists": ("Product name already exists", "نام محصول از قبل وجود دارد", "اسم المنتج موجود بالفعل"),
    "ProductSkuAlreadyExists": ("Product SKU already exists", "کد کالای محصول از قبل وجود دارد", "رمز منتج المنتج موجود بالفعل"),
    "OrderNotFound": ("Order not found", "سفارش یافت نشد", "الطلب غير موجود"),
    "PaymentNotFound": ("Payment not found", "پرداخت یافت نشد", "الدفع غير موجود"),
    "ProductNotFound": ("Product not found", "محصول یافت نشد", "المنتج غير موجود"),
    "ArticleNotFound": ("Article not found", "مقاله یافت نشد", "المقال غير موجود"),
    "PageNotFound": ("Page not found", "صفحه یافت نشد", "الصفحة غير موجودة"),
    "BundleNotFound": ("Bundle not found", "بسته یافت نشد", "الحزمة غير موجودة"),
    "CategoryNotFound": ("Category not found", "دسته‌بندی یافت نشد", "الفئة غير موجودة"),
    "CountryNotFound": ("Country not found", "کشور یافت نشد", "البلد غير موجود"),
    "DiscountNotFound": ("Discount not found", "تخفیف یافت نشد", "الخصم غير موجود"),
    "EmailNotFound": ("Email not found", "ایمیل یافت نشد", "البريد الإلكتروني غير موجود"),
    "LinkNotFound": ("Link not found", "لینک یافت نشد", "الرابط غير موجود"),
    "LinkSectionNotFound": ("Link section not found", "بخش لینک یافت نشد", "قسم الروابط غير موجود"),
    "ManufacturerNotFound": ("Manufacturer not found", "تولیدکننده یافت نشد", "الشركة المصنعة غير موجودة"),
    "MessageNotFound": ("Message not found", "پیام یافت نشد", "الرسالة غير موجودة"),
    "OrderDiscountNotFound": ("Order discount not found", "تخفیف سفارش یافت نشد", "خصم الطلب غير موجود"),
    "OrderItemNotFound": ("Order item not found", "آیتم سفارش یافت نشد", "عنصر الطلب غير موجود"),
    "ProductAttributeNotFound": ("Product attribute not found", "ویژگی محصول یافت نشد", "خاصية المنتج غير موجودة"),
    "ProductReviewNotFound": ("Product review not found", "نظر محصول یافت نشد", "مراجعة المنتج غير موجودة"),
    "ProductReviewHelpfulnessNotFound": ("Product review helpfulness not found", "رأی مفید بودن نظر یافت نشد", "تقييم فائدة المراجعة غير موجود"),
    "ProductTagNotFound": ("Product tag not found", "برچسب محصول یافت نشد", "وسم المنتج غير موجود"),
    "SearchTermNotFound": ("Search term not found", "عبارت جستجو یافت نشد", "مصطلح البحث غير موجود"),
    "ShipmentNotFound": ("Shipment not found", "ارسال یافت نشد", "الشحنة غير موجودة"),
    "ShipmentItemNotFound": ("Shipment item not found", "آیتم ارسال یافت نشد", "عنصر الشحنة غير موجود"),
    "ShoppingCartItemNotFound": ("Shopping cart item not found", "آیتم سبد خرید یافت نشد", "عنصر سلة التسوق غير موجود"),
    "SlideshowNotFound": ("Slideshow not found", "اسلایدشو یافت نشد", "عرض الشرائح غير موجود"),
    "StateProvinceNotFound": ("State/province not found", "استان یافت نشد", "المحافظة غير موجودة"),
    "SubscribeNotFound": ("Subscriber not found", "مشترک یافت نشد", "المشترك غير موجود"),
    "SubscribeLabelNotFound": ("Subscribe label not found", "برچسب اشتراک یافت نشد", "تسمية الاشتراك غير موجودة"),
    "TaxCategoryNotFound": ("Tax category not found", "دسته مالیاتی یافت نشد", "فئة الضريبة غير موجودة"),
    "TaxRateNotFound": ("Tax rate not found", "نرخ مالیات یافت نشد", "معدل الضريبة غير موجود"),
    "VariantNotFound": ("Variant not found", "گونه محصول یافت نشد", "المتغير غير موجود"),
    "SettingRowNotFound": ("The row not found", "ردیف یافت نشد", "الصف غير موجود"),
    "FileNotFound": ("File not found", "فایل یافت نشد", "الملف غير موجود"),
    "UserNotFound": ("User not found", "کاربر یافت نشد", "المستخدم غير موجود"),
    "UserIdentityNotFound": ("User identity not found", "هویت کاربر یافت نشد", "هوية المستخدم غير موجودة"),
    "RoleNotFound": ("Role not found", "نقش یافت نشد", "الدور غير موجود"),
    "PermissionNotFound": ("Permission not found", "مجوز یافت نشد", "الإذن غير موجود"),
    "MenuNotFound": ("Menu not found", "منو یافت نشد", "القائمة غير موجودة"),
    "TopicNotFound": ("Topic not found", "موضوع یافت نشد", "الموضوع غير موجود"),
    "TagNotFound": ("Tag not found", "برچسب یافت نشد", "الوسم غير موجود"),
    "ValidationFailed": ("Validation failed", "اعتبارسنجی ناموفق بود", "فشل التحقق"),
    "EmailInvalid": ("The email is invalid", "ایمیل نامعتبر است", "البريد الإلكتروني غير صالح"),
    "InvalidCustomer": ("Invalid customer", "مشتری نامعتبر است", "عميل غير صالح"),
    "InvalidRequest": ("Invalid request", "درخواست نامعتبر است", "طلب غير صالح"),
    "InvalidPushSubscription": ("Invalid push subscription", "اشتراک اعلان نامعتبر است", "اشتراك الإشعارات غير صالح"),
    "NoteRequired": ("Note is required", "یادداشت الزامی است", "الملاحظة مطلوبة"),
    "NoSenderSpecified": ("No sender has been specified", "فرستنده‌ای مشخص نشده است", "لم يتم تحديد مرسل"),
    "SmtpOperationFailed": ("SMTP operation failed", "عملیات SMTP ناموفق بود", "فشلت عملية SMTP"),
    "SmtpUsernameNotConfigured": ("Email SMTP username is not configured", "نام کاربری SMTP پیکربندی نشده است", "اسم مستخدم SMTP غير مكوّن"),
    "AmountNotValid": ("The amount is not valid", "مبلغ معتبر نیست", "المبلغ غير صالح"),
    "PaymentCreditCardOnly": ("Payment creation is only valid for credit card payment type", "ایجاد پرداخت فقط برای کارت اعتباری معتبر است", "إنشاء الدفع صالح فقط لنوع بطاقة الائتمان"),
    "OrderCannotUpdateDeleted": ("Cannot update a deleted order. Restore it first.", "نمی‌توان سفارش حذف‌شده را به‌روزرسانی کرد. ابتدا بازیابی کنید.", "لا يمكن تحديث طلب محذوف. قم باستعادته أولاً."),
    "OrderCannotDeleteReferenced": ("This order cannot be permanently deleted because it is referenced by other records.", "این سفارش به‌دلیل ارجاع از سایر رکوردها قابل حذف دائمی نیست.", "لا يمكن حذف هذا الطلب نهائيًا لأنه مرتبط بسجلات أخرى."),
    "ProductCannotDeleteHasOrders": ("This product cannot be permanently deleted because it has related orders.", "این محصول به‌دلیل وجود سفارش‌های مرتبط قابل حذف دائمی نیست.", "لا يمكن حذف هذا المنتج نهائيًا لوجود طلبات مرتبطة."),
    "ProductCannotDeleteReferenced": ("This product cannot be permanently deleted because it is referenced by other records.", "این محصول به‌دلیل ارجاع از سایر رکوردها قابل حذف دائمی نیست.", "لا يمكن حذف هذا المنتج نهائيًا لأنه مرتبط بسجلات أخرى."),
    "ManufacturerCannotDeleteHasItems": ("The manufacturer has associated items and cannot be deleted", "تولیدکننده آیتم مرتبط دارد و قابل حذف نیست", "الشركة المصنعة لديها عناصر مرتبطة ولا يمكن حذفها"),
    "OnlyPendingOrdersCanCancel": ("Only pending orders can be cancelled", "فقط سفارش‌های در انتظار قابل لغو هستند", "يمكن إلغاء الطلبات المعلقة فقط"),
    "OnlyPendingOrdersCanCancelByAdmin": ("Only pending orders can be cancelled by admin cancel action.", "فقط سفارش‌های در انتظار با عملیات لغو ادمین قابل لغو هستند.", "يمكن إلغاء الطلبات المعلقة فقط عبر إجراء إلغاء المسؤول."),
    "CannotCancelPaidOrder": ("Cannot cancel a paid order with this action.", "با این عملیات نمی‌توان سفارش پرداخت‌شده را لغو کرد.", "لا يمكن إلغاء طلب مدفوع بهذا الإجراء."),
    "OnlyPendingUnpaidCanRetryPayment": ("Only pending unpaid orders can retry payment", "فقط سفارش‌های در انتظار و پرداخت‌نشده می‌توانند پرداخت را تکرار کنند", "يمكن إعادة محاولة الدفع فقط للطلبات المعلقة غير المدفوعة"),
    "RetryPaymentZarinPalOnly": ("Retry payment is only available for bank (ZarinPal) payments", "تکرار پرداخت فقط برای پرداخت بانکی (زرین‌پال) در دسترس است", "إعادة محاولة الدفع متاحة فقط لمدفوعات البنك (زرين بال)"),
    "OrderAlreadyPaid": ("Order is already paid", "سفارش از قبل پرداخت شده است", "الطلب مدفوع بالفعل"),
    "OrderAlreadyHasSuccessfulPayment": ("Order already has a successful payment", "سفارش از قبل پرداخت موفق دارد", "الطلب لديه دفعة ناجحة بالفعل"),
    "StockQuantityCannotBeNegative": ("Stock quantity cannot be negative", "موجودی نمی‌تواند منفی باشد", "لا يمكن أن تكون كمية المخزون سالبة"),
    "ItemAlreadyInWishlist": ("Item already in wishlist", "آیتم از قبل در علاقه‌مندی‌هاست", "العنصر موجود بالفعل في قائمة الأمنيات"),
    "ItemNotFoundInCart": ("Item not found in cart", "آیتم در سبد خرید یافت نشد", "العنصر غير موجود في السلة"),
    "ItemNotFoundInWishlist": ("Item not found in wishlist", "آیتم در علاقه‌مندی‌ها یافت نشد", "العنصر غير موجود في قائمة الأمنيات"),
    "UserReviewAlreadyAdded": ("User review already added", "نظر کاربر از قبل ثبت شده است", "تمت إضافة مراجعة المستخدم بالفعل"),
    "UserReviewNotFound": ("User review not found", "نظر کاربر یافت نشد", "مراجعة المستخدم غير موجودة"),
    "UserReviewNotAuthorized": ("User review not authorized", "مجاز به دسترسی به این نظر نیستید", "مراجعة المستخدم غير مصرح بها"),
    "NotAllowedUpdateMessageSent": ("Not allowed to update a message that was sent", "به‌روزرسانی پیام ارسال‌شده مجاز نیست", "غير مسموح بتحديث رسالة تم إرسالها"),
    "NotAllowedDeleteMessageSent": ("Not allowed to delete a message that was sent", "حذف پیام ارسال‌شده مجاز نیست", "غير مسموح بحذف رسالة تم إرسالها"),
    "NotAllowedUpdateEmailSent": ("Not allowed to update an email that was sent", "به‌روزرسانی ایمیل ارسال‌شده مجاز نیست", "غير مسموح بتحديث بريد تم إرساله"),
    "SubscribeLabelHasChildren": ("The subscribe label has children and cannot be deleted", "برچسب اشتراک زیرمجموعه دارد و قابل حذف نیست", "تسمية الاشتراك لديها عناصر فرعية ولا يمكن حذفها"),
    "MenuNotAllowedParentOfAnother": ("Not allowed because this menu is parent of another menu", "مجاز نیست چون این منو والد منوی دیگری است", "غير مسموح لأن هذه القائمة أصل لقائمة أخرى"),
    "TopicNotAllowedParentOfAnother": ("Not allowed because this topic is parent of another topic", "مجاز نیست چون این موضوع والد موضوع دیگری است", "غير مسموح لأن هذا الموضوع أصل لموضوع آخر"),
    "TopicNotAllowedRelatedArticles": ("Not allowed because this topic is related to some articles", "مجاز نیست چون این موضوع به مقالاتی مرتبط است", "غير مسموح لأن هذا الموضوع مرتبط ببعض المقالات"),
    "LinkSectionNotAllowedParentOfLinks": ("Not allowed because this section is parent of some links", "مجاز نیست چون این بخش والد برخی لینک‌هاست", "غير مسموح لأن هذا القسم أصل لبعض الروابط"),
    "PermissionDeleteNotAllowedHasRoles": ("Not allowed because this permission has roles", "مجاز نیست چون این مجوز به نقش‌هایی متصل است", "غير مسموح لأن هذا الإذن مرتبط بأدوار"),
    "RoleDeleteNotAllowedHasPermissions": ("Not allowed because this role has permissions", "مجاز نیست چون این نقش مجوز دارد", "غير مسموح لأن هذا الدور لديه أذونات"),
    "RoleDeleteNotAllowedHasUsers": ("Not allowed because this role has users", "مجاز نیست چون این نقش کاربر دارد", "غير مسموح لأن هذا الدور لديه مستخدمون"),
    "CouponCodeRequiredWhenEnabled": ("Coupon code is required when RequiresCouponCode is enabled", "وقتی کد تخفیف الزامی است، کد باید وارد شود", "رمز القسيمة مطلوب عند تفعيل يتطلب رمز قسيمة"),
    "InventoryNotFoundForProductVariant": ("Inventory not found for product variant {0}", "موجودی برای گونه محصول {0} یافت نشد", "المخزون غير موجود لمتغير المنتج {0}"),
    "InvalidResetLinkOrEmail": ("Invalid reset link or email", "لینک بازیابی یا ایمیل نامعتبر است", "رابط إعادة التعيين أو البريد غير صالح"),
    "InvalidOrExpiredResetToken": ("Invalid or expired reset token", "توکن بازیابی نامعتبر یا منقضی است", "رمز إعادة التعيين غير صالح أو منتهٍ"),
    "PleaseWaitBeforeNewCode": ("Please wait before requesting a new code", "لطفاً قبل درخواست کد جدید صبر کنید", "يرجى الانتظار قبل طلب رمز جديد"),
    "SmsServiceNotEnabled": ("SMS service is not enabled", "سرویس پیامک فعال نیست", "خدمة الرسائل القصيرة غير مفعلة"),
    "VerificationCodeSms": ("Your verification code is: {0}", "کد تأیید شما: {0}", "رمز التحقق الخاص بك هو: {0}"),
    "FailedToSendVerificationCode": ("Failed to send verification code", "ارسال کد تأیید ناموفق بود", "فشل إرسال رمز التحقق"),
    "VerificationCodeExpiredOrNotSent": ("Verification code has expired or was not sent", "کد تأیید منقضی شده یا ارسال نشده است", "انتهت صلاحية رمز التحقق أو لم يتم إرساله"),
    "TooManyVerificationAttempts": ("Too many failed attempts. Please request a new code.", "تلاش‌های ناموفق زیاد است. لطفاً کد جدید درخواست کنید.", "محاولات فاشلة كثيرة. يرجى طلب رمز جديد."),
    "InvalidVerificationCode": ("Invalid verification code", "کد تأیید نامعتبر است", "رمز التحقق غير صالح"),
    "RequireConfirmedEmailFailed": ("Require confirmed email action failed", "عملیات تأیید ایمیل الزامی ناموفق بود", "فشل إجراء تأكيد البريد المطلوب"),
    "ConfirmEmail": ("Confirm email", "تأیید ایمیل", "تأكيد البريد الإلكتروني"),
    "UsernameOrEmailAlreadyExists": ("The username or email already exists.; Requested By: {0}", "نام کاربری یا ایمیل از قبل وجود دارد؛ درخواست‌کننده: {0}", "اسم المستخدم أو البريد موجود بالفعل؛ بواسطة: {0}"),
    "PasswordChangeSucceeded": ("Successfully changed password; Requested By: {0}", "رمز عبور با موفقیت تغییر کرد؛ درخواست‌کننده: {0}", "تم تغيير كلمة المرور بنجاح؛ بواسطة: {0}"),
    "PasswordChangeFailed": ("Failed to change password; Requested By: {0}", "تغییر رمز عبور ناموفق بود؛ درخواست‌کننده: {0}", "فشل تغيير كلمة المرور؛ بواسطة: {0}"),
}


def entry(name: str, value: str) -> str:
    v = value.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    return f'  <data name="{name}" xml:space="preserve">\n    <value>{v}</value>\n  </data>\n'


def main() -> None:
    base = Path(r"D:\My Repos\clothingshop\clothingshop.backend\Hydra.Kernel\Resources")
    for lang, idx in [("en", 0), ("fa", 1), ("ar", 2)]:
        path = base / f"SharedResource.{lang}.resx"
        text = path.read_text(encoding="utf-8")
        block = ""
        for k, vals in keys.items():
            if f'name="{k}"' in text:
                continue
            block += entry(k, vals[idx])
        if not block:
            print(lang, "nothing to add")
            continue
        text = text.replace("</root>", block + "</root>")
        path.write_text(text, encoding="utf-8")
        print(lang, "added", block.count("<data name="), "keys")


if __name__ == "__main__":
    main()
