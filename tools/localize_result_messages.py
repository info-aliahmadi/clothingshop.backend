# -*- coding: utf-8 -*-
"""Replace hardcoded result.Message / Error descriptions and inject IStringLocalizer."""
from __future__ import annotations

import re
from pathlib import Path

ROOT = Path(r"D:\My Repos\clothingshop\clothingshop.backend")

# Exact literal -> SharedResource key
MESSAGE_MAP: dict[str, str] = {
    "Access denied": "AccessDenied",
    "The Id already exist": "IdAlreadyExists",
    "The Name already exist": "NameAlreadyExists",
    "The Name already exists": "NameAlreadyExists",
    "The Title already exist": "TitleAlreadyExists",
    "The Key already exist": "KeyAlreadyExists",
    "The Subject already exist": "SubjectAlreadyExists",
    "The SKU already exists": "SkuAlreadyExists",
    "The TaxRate already exist": "TaxRateAlreadyExists",
    "The file Is already Existed": "FileAlreadyExists",
    "The menu existed": "MenuAlreadyExists",
    "The menu name existed": "MenuNameAlreadyExists",
    "The topic existed": "TopicAlreadyExists",
    "The topic name existed": "TopicNameAlreadyExists",
    "The tag existed": "TagAlreadyExists",
    "The tag name existed": "TagNameAlreadyExists",
    "The Message already exist": "MessageAlreadyExists",
    "The permission existed": "PermissionAlreadyExists",
    "Order not found": "OrderNotFound",
    "The Order not found": "OrderNotFound",
    "Order Not Found!": "OrderNotFound",
    "Payment not found": "PaymentNotFound",
    "The Payment not found": "PaymentNotFound",
    "The Product not found": "ProductNotFound",
    "The Article not found": "ArticleNotFound",
    "The Page not found": "PageNotFound",
    "The Address not found": "AddressNotFound",
    "The Bundle not found": "BundleNotFound",
    "The Category not found": "CategoryNotFound",
    "The Country not found": "CountryNotFound",
    "The Discount not found": "DiscountNotFound",
    "The Email not found": "EmailNotFound",
    "The Link not found": "LinkNotFound",
    "The Link Section not found": "LinkSectionNotFound",
    "The Manufacturer not found": "ManufacturerNotFound",
    "The Message not found": "MessageNotFound",
    "The message not found": "MessageNotFound",
    "The OrderDiscount not found": "OrderDiscountNotFound",
    "The OrderItem not found": "OrderItemNotFound",
    "The Product Attribute not found": "ProductAttributeNotFound",
    "The ProductReview not found": "ProductReviewNotFound",
    "The ProductReviewHelpfulness not found": "ProductReviewHelpfulnessNotFound",
    "The ProductTag not found": "ProductTagNotFound",
    "The SearchTerm not found": "SearchTermNotFound",
    "The Shipment not found": "ShipmentNotFound",
    "The ShipmentItem not found": "ShipmentItemNotFound",
    "The ShoppingCartItem not found": "ShoppingCartItemNotFound",
    "The Slideshow not found": "SlideshowNotFound",
    "The StateProvince not found": "StateProvinceNotFound",
    "The Subscribe not found": "SubscribeNotFound",
    "The SubscribeLabel not found": "SubscribeLabelNotFound",
    "The TaxCategory not found": "TaxCategoryNotFound",
    "The TaxRate not found": "TaxRateNotFound",
    "The Variant not found": "VariantNotFound",
    "The row not found": "SettingRowNotFound",
    "File Not Found": "FileNotFound",
    "User not found": "UserNotFound",
    "userIdentity not found": "UserIdentityNotFound",
    "Validation failed.": "ValidationFailed",
    "The Email is Invalid!": "EmailInvalid",
    "Invalid Email": "EmailInvalid",
    "The Email already exist": "EmailAlreadyExists",
    "The coupon code already exists.": "CouponCodeAlreadyExists",
    "Invalid customer": "InvalidCustomer",
    "Invalid request": "InvalidRequest",
    "Invalid push subscription": "InvalidPushSubscription",
    "Note is required": "NoteRequired",
    "No sender has been specified.": "NoSenderSpecified",
    "SMTP Operation Failed": "SmtpOperationFailed",
    "The amount is Not Valid": "AmountNotValid",
    "Create payment just valid for Credit Card payment type": "PaymentCreditCardOnly",
    "Cannot update a deleted order. Restore it first.": "OrderCannotUpdateDeleted",
    "This order cannot be permanently deleted because it is referenced by other records.": "OrderCannotDeleteReferenced",
    "This product cannot be permanently deleted because it has related orders.": "ProductCannotDeleteHasOrders",
    "This product cannot be permanently deleted because it is referenced by other records.": "ProductCannotDeleteReferenced",
    "The Manufacturer has associated items and cannot be deleted": "ManufacturerCannotDeleteHasItems",
    "Only pending orders can be cancelled": "OnlyPendingOrdersCanCancel",
    "Only pending orders can be cancelled by admin cancel action.": "OnlyPendingOrdersCanCancelByAdmin",
    "Cannot cancel a paid order with this action.": "CannotCancelPaidOrder",
    "Only pending unpaid orders can retry payment": "OnlyPendingUnpaidCanRetryPayment",
    "Retry payment is only available for bank (ZarinPal) payments": "RetryPaymentZarinPalOnly",
    "Order is already paid": "OrderAlreadyPaid",
    "Order already has a successful payment": "OrderAlreadyHasSuccessfulPayment",
    "Stock quantity cannot be negative": "StockQuantityCannotBeNegative",
    "Item already in wishlist": "ItemAlreadyInWishlist",
    "Item not found in cart": "ItemNotFoundInCart",
    "Item not found in wishlist": "ItemNotFoundInWishlist",
    "The User Review Added Already!": "UserReviewAlreadyAdded",
    "The User Review not found": "UserReviewNotFound",
    "The User Review not authorized": "UserReviewNotAuthorized",
    "Not allowed to update message was sent": "NotAllowedUpdateMessageSent",
    "Not allowed to delete message was sent": "NotAllowedDeleteMessageSent",
    "Not allowed to update email was sent": "NotAllowedUpdateEmailSent",
    "The SubscribeLabel Has Any Child": "SubscribeLabelHasChildren",
    "Is Not Allowed. because this menu parent of another menu": "MenuNotAllowedParentOfAnother",
    "Is Not Allowed. because this topic parent of another topic": "TopicNotAllowedParentOfAnother",
    "Is Not Allowed. because this topic is related to some Articles": "TopicNotAllowedRelatedArticles",
    "Is Not Allowed. because this Section is parent of some link": "LinkSectionNotAllowedParentOfLinks",
    "The menu not found": "MenuNotFound",
    "The topic not found": "TopicNotFound",
    "The tag not found": "TagNotFound",
    "Product name is Existed.": "ProductNameAlreadyExists",
    "Product Sku is Existed.": "ProductSkuAlreadyExists",
    "Coupon code is required when RequiresCouponCode is enabled.": "CouponCodeRequiredWhenEnabled",
    "EmailSetting.SmtpUsername is empty; configure NotificationSetting:EmailSetting.": "SmtpUsernameNotConfigured",
    "Invalid reset link or email.": "InvalidResetLinkOrEmail",
    "Invalid or expired reset token.": "InvalidOrExpiredResetToken",
}

# Auth localizer key remaps (old sentence key -> PascalCase)
AUTH_KEY_MAP: dict[str, str] = {
    "The User Not Found": "UserNotFound",
    "The user not found": "UserNotFound",
    "The Username already exist": "UsernameAlreadyExists",
    "The Email already exist": "EmailAlreadyExists",
    "The PhoneNumber already exist": "PhoneNumberAlreadyExists",
    "The role existed": "RoleAlreadyExists",
    "The role Not Found": "RoleNotFound",
    "The role not found": "RoleNotFound",
    "The role name existed": "RoleNameAlreadyExists",
    "The role and permission assigned already": "RolePermissionAlreadyAssigned",
    "The permission Not Found": "PermissionNotFound",
    "The permission not found": "PermissionNotFound",
    "The permission existed": "PermissionAlreadyExists",
    "The permission name existed": "PermissionNameAlreadyExists",
    "Is Not Allowed. because this permission have role": "PermissionDeleteNotAllowedHasRoles",
    "Is Not Allowed. because this role have permission": "RoleDeleteNotAllowedHasPermissions",
    "Is Not Allowed. because this role have User": "RoleDeleteNotAllowedHasUsers",
    "Please wait before requesting a new code.": "PleaseWaitBeforeNewCode",
    "SMS service is not enabled.": "SmsServiceNotEnabled",
    "Your verification code is: {0}": "VerificationCodeSms",
    "Failed to send verification code.": "FailedToSendVerificationCode",
    "Verification code has expired or was not sent.": "VerificationCodeExpiredOrNotSent",
    "Too many failed attempts. Please request a new code.": "TooManyVerificationAttempts",
    "Invalid verification code.": "InvalidVerificationCode",
    "RequireConfirmedEmail action throw an error": "RequireConfirmedEmailFailed",
    "ConfirmEmail": "ConfirmEmail",
    "The username or email already exist.; Requested By: {0}": "UsernameOrEmailAlreadyExists",
    "Successfully changed password; Requested By: ": "PasswordChangeSucceeded",
    "Failed to chnage password; Requested By: ": "PasswordChangeFailed",
    "InvoiceOrderNotFound": "OrderNotFound",
}

SERVICE_FILES = [
    "Hydra.Order.Api/Service/OrderService.cs",
    "Hydra.Order.Api/Service/PaymentService.cs",
    "Hydra.Order.Api/Service/ShipmentService.cs",
    "Hydra.Order.Api/Service/ShipmentItemService.cs",
    "Hydra.Order.Api/Service/OrderItemService.cs",
    "Hydra.Order.Api/Service/OrderDiscountService.cs",
    "Hydra.Order.Api/Service/ShoppingCartItemService.cs",
    "Hydra.Product.Api/Service/ProductService.cs",
    "Hydra.Product.Api/Service/CategoryService.cs",
    "Hydra.Product.Api/Service/ManufacturerService.cs",
    "Hydra.Product.Api/Service/BundleService.cs",
    "Hydra.Product.Api/Service/ProductAttributeService.cs",
    "Hydra.Product.Api/Service/ProductTagService.cs",
    "Hydra.Product.Api/Service/ProductReviewService.cs",
    "Hydra.Product.Api/Service/ProductReviewHelpfulnessService.cs",
    "Hydra.Common.Api/Services/AddressService.cs",
    "Hydra.Common.Api/Services/DiscountService.cs",
    "Hydra.Common.Api/Services/CountryService.cs",
    "Hydra.Common.Api/Services/StateProvinceService.cs",
    "Hydra.Common.Api/Services/TaxRateService.cs",
    "Hydra.Common.Api/Services/TaxCategoryService.cs",
    "Hydra.Common.Api/Services/SearchTermService.cs",
    "Hydra.Inventory.Api/Services/VariantService.cs",
    "Hydra.Cms.Api/Services/PageService.cs",
    "Hydra.Cms.Api/Services/ArticleService.cs",
    "Hydra.Cms.Api/Services/MenuService.cs",
    "Hydra.Cms.Api/Services/LinkService.cs",
    "Hydra.Cms.Api/Services/LinkSectionService.cs",
    "Hydra.Cms.Api/Services/TagService.cs",
    "Hydra.Cms.Api/Services/TopicService.cs",
    "Hydra.Cms.Api/Services/SlideshowService.cs",
    "Hydra.Crm.Api/Services/MessageService.cs",
    "Hydra.Crm.Api/Services/EmailInboxService.cs",
    "Hydra.Crm.Api/Services/EmailOutboxService.cs",
    "Hydra.Crm.Api/Services/SubscribeService.cs",
    "Hydra.Crm.Api/Services/SubscribeLabelService.cs",
    "Hydra.Crm.Api/Services/PushSubscriptionService.cs",
    "Hydra.FileStorage.Api/Services/FileStorageService.cs",
    "Hydra.Kernel/Setting/Service/SettingService.cs",
    "Hydra.Infrastructure/Notification/Email/Service/EmailService.cs",
    "Hydra.Auth.Core/Service/PermissionService.cs",
    "Hydra.Auth.Core/Service/RoleService.cs",
    "Hydra.Auth.Core/Service/UserService.cs",
    "Hydra.Auth.Api/Handler/AccountHandler.cs",
]


def inject_localizer(text: str) -> str:
    if "IStringLocalizer<SharedResource>" in text or "IStringLocalizer<SharedResource> " in text:
        return text

    if "using Hydra.Kernel.Resources;" not in text:
        # insert after last using
        usings = list(re.finditer(r"^using [^;]+;\s*$", text, re.M))
        if usings:
            last = usings[-1]
            insert_at = last.end()
            extra = ""
            if "using Microsoft.Extensions.Localization;" not in text:
                extra += "\nusing Microsoft.Extensions.Localization;"
            extra += "\nusing Hydra.Kernel.Resources;"
            text = text[:insert_at] + extra + text[insert_at:]

    # Find class and constructor
    class_m = re.search(r"public\s+class\s+(\w+)\s*[:{]", text)
    if not class_m:
        return text
    class_name = class_m.group(1)

    # Add field after opening brace of class or after existing fields
    if "_sharedlocalizer" not in text:
        # insert after first private readonly field block or after class {
        field_line = "        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;\n"
        # After class opening brace
        brace = text.find("{", class_m.end() - 1)
        # Prefer after last private readonly before constructor
        ctor = re.search(rf"public\s+{class_name}\s*\(", text)
        if ctor:
            before = text[: ctor.start()]
            fields = list(re.finditer(r"^\s*private\s+readonly\s+.+$", before, re.M))
            if fields:
                pos = fields[-1].end()
                # include newline after
                if pos < len(text) and text[pos] == "\n":
                    pos += 1
                text = text[:pos] + field_line + text[pos:]
            else:
                text = text[: brace + 1] + "\n" + field_line + text[brace + 1 :]
        else:
            return text

    # Update constructor signature
    ctor = re.search(rf"(public\s+{class_name}\s*\()([^)]*)(\))", text)
    if not ctor:
        return text
    params = ctor.group(2).strip()
    if "IStringLocalizer<SharedResource>" in params:
        pass
    else:
        new_params = params
        if new_params and not new_params.endswith(","):
            # keep formatting - append with comma
            if "\n" in new_params:
                new_params = new_params.rstrip() + ",\n            IStringLocalizer<SharedResource> sharedlocalizer"
            else:
                new_params = new_params + ", IStringLocalizer<SharedResource> sharedlocalizer"
        else:
            new_params = "IStringLocalizer<SharedResource> sharedlocalizer"
        text = text[: ctor.start(2)] + new_params + text[ctor.end(2) :]

    # Assign in constructor body if missing
    if "_sharedlocalizer = sharedlocalizer" not in text and "_sharedlocalizer = " not in text:
        # Find constructor body first assignment area
        ctor2 = re.search(rf"public\s+{class_name}\s*\([^)]*\)\s*\{{", text)
        if ctor2:
            body_start = ctor2.end()
            # insert after last assignment of other fields, or at start of body
            assign = "_sharedlocalizer = sharedlocalizer;\n"
            # find closing of ctor roughly: first unmatched } is hard; insert after last this.x = 
            # simpler: insert right after {
            text = text[:body_start] + "\n            _sharedlocalizer = sharedlocalizer;" + text[body_start:]

    return text


def replace_messages(text: str) -> str:
    # result.Message = "..."
    for literal, key in MESSAGE_MAP.items():
        lit = literal.replace("\\", "\\\\")
        text = text.replace(f'result.Message = "{literal}";', f'result.Message = _sharedlocalizer["{key}"];')
        text = text.replace(f"result.Message = '{literal}';", f'result.Message = _sharedlocalizer["{key}"];')

    # Error descriptions: new Error(..., "literal")
    for literal, key in MESSAGE_MAP.items():
        text = text.replace(f', "{literal}")', f', _sharedlocalizer["{key}"])')
        text = text.replace(f', "{literal}" )', f', _sharedlocalizer["{key}"])')
        # Description = "..."
        text = text.replace(f'Description = "{literal}"', f'Description = _sharedlocalizer["{key}"]')

    # Inventory interpolated
    text = re.sub(
        r'\$"Inventory not found for product variant \{([^}]+)\}"',
        r'_sharedlocalizer["InventoryNotFoundForProductVariant", \1]',
        text,
    )

    # Auth localizer remaps
    for old, new in AUTH_KEY_MAP.items():
        text = text.replace(f'_sharedlocalizer["{old}"]', f'_sharedlocalizer["{new}"]')
        # string.Format patterns with trailing
        text = text.replace(f'_sharedlocalizer["{old}"', f'_sharedlocalizer["{new}"')

    # InvoiceOrderNotFound already mapped via AUTH_KEY_MAP

    return text


def process_file(rel: str) -> None:
    path = ROOT / rel.replace("/", "\\")
    if not path.exists():
        print("MISSING", rel)
        return
    original = path.read_text(encoding="utf-8")
    text = original
    # AccountHandler uses method-injected localizer named _sharedlocalizer already in params
    if "AccountHandler.cs" in rel:
        text = replace_messages(text)
        # AccountHandler may still have hardcoded - also map userIdentity
    else:
        text = inject_localizer(text)
        text = replace_messages(text)

    if text != original:
        path.write_text(text, encoding="utf-8")
        print("UPDATED", rel)
    else:
        print("unchanged", rel)


def main() -> None:
    for f in SERVICE_FILES:
        process_file(f)


if __name__ == "__main__":
    main()
