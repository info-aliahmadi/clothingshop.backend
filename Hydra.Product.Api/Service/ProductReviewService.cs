using Hydra.Product.Core.Interfaces.Settings;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Product.Core.Interfaces;
using Hydra.Product.Core.Models;
using Microsoft.EntityFrameworkCore;
using Hydra.Kernel.Extension;
using Hydra.Auth.Domain;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel;
using Hydra.Kernel.Constants;
using MiniValidation;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Product.Api.Services
{
    public class ProductReviewService : IProductReviewService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly IProductReviewSettingService _reviews;

        public ProductReviewService(
            IProductReviewSettingService reviews,
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IStringLocalizer<SharedResource> sharedlocalizer,
            ICustomerNotificationService customerNotificationService)
        {
            _sharedlocalizer = sharedlocalizer;
            _reviews = reviews;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _customerNotificationService = customerNotificationService;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        public async Task<Result<List<ProductReviewModel>>> GetProductReviews(int productId)
        {
            var result = new Result<List<ProductReviewModel>>();

            var list = await _queryRepository.Table<ProductReview>().Where(x => x.ProductId == productId && x.IsApproved == true).Include(x => x.User)
                .Select(productReview => new ProductReviewModel()
                {
                    Id = productReview.Id,
                    ProductId = productReview.ProductId,
                    IsApproved = productReview.IsApproved,
                    ReviewText = productReview.ReviewText,
                    ReplyText = productReview.ReplyText,
                    CustomerNotifiedOfReply = productReview.CustomerNotifiedOfReply,
                    Rating = productReview.Rating,
                    CreatedOnUtc = productReview.CreatedOnUtc,
                    UserId = productReview.UserId,
                    User = new AuthorModel()
                    {
                        Id = productReview.UserId,
                        Name = productReview.User.Name,
                        UserName = productReview.User.UserName,
                        Avatar = productReview.User.Avatar
                    }

                }).OrderByDescending(x => x.Id).ToListAsync();

            result.Data = list;

            return result;
        }


        /// <summary>
        ///
        /// </summary>
        /// <param name="productReviewModel"></param>
        /// <returns></returns>
        public async Task<Result<ProductReviewModel>> AddUserReview(ProductReviewModel productReviewModel)
        {
            var result = new Result<ProductReviewModel>();
            try
            {
                if (HydraHelper.ExceedsMaxLength(productReviewModel.ReviewText, InputLengthLimits.ReviewText)
                    || !MiniValidator.TryValidate(productReviewModel, out _))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["InvalidValidation"] ?? "Invalid review.";
                    result.Errors.Add(new Error(nameof(productReviewModel.ReviewText), "Review text exceeds the maximum allowed length."));
                    return result;
                }

                bool userReviewExist = _queryRepository.Table<ProductReview>().Any(x => x.UserId == productReviewModel.UserId && x.ProductId == productReviewModel.ProductId);
                if (userReviewExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["UserReviewAlreadyAdded"];
                    return result;
                }
                var productReview = new ProductReview()
                {
                    UserId = productReviewModel.UserId,
                    ProductId = productReviewModel.ProductId,
                    IsApproved = _reviews.Current.AutoApprove,
                    ReviewText = HydraHelper.SanitizeText(productReviewModel.ReviewText),
                    ReplyText = null,
                    CustomerNotifiedOfReply = productReviewModel.CustomerNotifiedOfReply,
                    Rating = productReviewModel.Rating,
                    HelpfulYesTotal = 0,
                    HelpfulNoTotal = 0,
                    CreatedOnUtc = DateTime.UtcNow
                };

                await _commandRepository.InsertAsync(productReview);
                await _commandRepository.SaveChangesAsync();

                await UpdateProductReviewStatisticsAsync(productReviewModel.ProductId, 0, false, productReview.Rating, productReview.IsApproved, false);

                productReviewModel.Id = productReview.Id;
                productReviewModel.IsApproved = productReview.IsApproved;
                productReviewModel.CreatedOnUtc = productReview.CreatedOnUtc;

                var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == productReviewModel.ProductId);
                var reviewUser = await _queryRepository.Table<User>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == productReviewModel.UserId);

                if (reviewUser is not null)
                {
                    productReviewModel.User = new AuthorModel
                    {
                        Id = reviewUser.Id,
                        Name = reviewUser.Name,
                        UserName = reviewUser.UserName,
                        Email = reviewUser.Email,
                        Avatar = reviewUser.Avatar
                    };
                }

                if (product is not null)
                {
                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.ReviewAdded, new CustomerNotificationPayload
                    {
                        ToEmail = reviewUser?.Email,
                        ToPhone = reviewUser?.PhoneNumber,
                        CustomerName = reviewUser?.Name,
                        UserId = productReviewModel.UserId,
                        RelatedEntityType = "ProductReview",
                        RelatedEntityId = productReview.Id,
                        ProductName = product.Name,
                    });
                }

                result.Data = productReviewModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        private async Task UpdateProductReviewStatisticsAsync(int productId, int oldRating, bool oldIsApproved, int newRating, bool newIsApproved, bool deleted)
        {
            var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().FirstAsync(x => x.Id == productId);

            if (deleted)
            {
                if (oldIsApproved)
                {
                    product.ApprovedTotalReviews--;
                    product.ApprovedRatingSum -= oldRating;
                }
            }
            else
            {
                if (oldIsApproved && newIsApproved)
                {
                    product.ApprovedRatingSum += (newRating - oldRating);
                }
                else if (oldIsApproved && !newIsApproved)
                {
                    product.ApprovedTotalReviews--;
                    product.ApprovedRatingSum -= oldRating;
                }
                else if (!oldIsApproved && newIsApproved)
                {
                    product.ApprovedTotalReviews++;
                    product.ApprovedRatingSum += newRating;
                }
            }

            _commandRepository.Update(product);
            await _commandRepository.SaveChangesAsync();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="productReviewModel"></param>
        /// <returns></returns>
        public async Task<Result<ProductReviewModel>> UpdateUserReview(ProductReviewModel productReviewModel)
        {
            var result = new Result<ProductReviewModel>();
            try
            {
                var productReview = await _queryRepository.Table<ProductReview>().FirstAsync(x => x.Id == productReviewModel.Id);
                if (productReview is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["UserReviewNotFound"];
                    return result;
                }
                if (productReview.UserId != productReviewModel.UserId)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["UserReviewNotAuthorized"];
                    return result;
                }

                if (HydraHelper.ExceedsMaxLength(productReviewModel.ReviewText, InputLengthLimits.ReviewText)
                    || !MiniValidator.TryValidate(productReviewModel, out _))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["InvalidValidation"] ?? "Invalid review.";
                    result.Errors.Add(new Error(nameof(productReviewModel.ReviewText), "Review text exceeds the maximum allowed length."));
                    return result;
                }

                var oldRating = productReview.Rating;
                var oldIsApproved = productReview.IsApproved;

                productReview.IsApproved = _reviews.Current.AutoApprove;
                productReview.ReviewText = HydraHelper.SanitizeText(productReviewModel.ReviewText);
                productReview.CustomerNotifiedOfReply = productReviewModel.CustomerNotifiedOfReply;
                productReview.Rating = productReviewModel.Rating;

                _commandRepository.Update(productReview);
                await _commandRepository.SaveChangesAsync();

                await UpdateProductReviewStatisticsAsync(productReview.ProductId, oldRating, oldIsApproved, productReview.Rating, productReview.IsApproved, false);

                productReviewModel.IsApproved = productReview.IsApproved;
                productReviewModel.CreatedOnUtc = productReview.CreatedOnUtc;

                var reviewUser = await _queryRepository.Table<User>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == productReview.UserId);
                if (reviewUser is not null)
                {
                    productReviewModel.User = new AuthorModel
                    {
                        Id = reviewUser.Id,
                        Name = reviewUser.Name,
                        UserName = reviewUser.UserName,
                        Email = reviewUser.Email,
                        Avatar = reviewUser.Avatar
                    };
                }

                result.Data = productReviewModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<ProductReviewModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<ProductReviewModel>>();

            var list = await (from productReview in _queryRepository.Table<ProductReview>()
                              select new ProductReviewModel()
                              {
                                  Id = productReview.Id,
                                  UserId = productReview.UserId,
                                  ProductId = productReview.ProductId,
                                  IsApproved = productReview.IsApproved,
                                  ReviewText = productReview.ReviewText,
                                  ReplyText = productReview.ReplyText,
                                  CustomerNotifiedOfReply = productReview.CustomerNotifiedOfReply,
                                  Rating = productReview.Rating,
                                  CreatedOnUtc = productReview.CreatedOnUtc,
                                  //ProductReviewHelpfulnesses = productReview.ProductReviewHelpfulnesses,

                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<ProductReviewModel>> GetById(int id)
        {
            var result = new Result<ProductReviewModel>();
            var productReview = await _queryRepository.Table<ProductReview>().FirstOrDefaultAsync(x => x.Id == id);

            var productReviewModel = new ProductReviewModel()
            {
                Id = productReview.Id,
                UserId = productReview.UserId,
                ProductId = productReview.ProductId,
                IsApproved = productReview.IsApproved,
                ReviewText = productReview.ReviewText,
                ReplyText = productReview.ReplyText,
                CustomerNotifiedOfReply = productReview.CustomerNotifiedOfReply,
                Rating = productReview.Rating,
                CreatedOnUtc = productReview.CreatedOnUtc,
                //ProductReviewHelpfulnesses = productReview.ProductReviewHelpfulnesses,

            };
            result.Data = productReviewModel;

            return result;
        }


        /// <summary>
        ///
        /// </summary>
        /// <param name="productReviewModel"></param>
        /// <returns></returns>
        public async Task<Result<ProductReviewModel>> Update(ProductReviewModel productReviewModel)
        {
            var result = new Result<ProductReviewModel>();
            try
            {
                var productReview = await _queryRepository.Table<ProductReview>().FirstOrDefaultAsync(x => x.Id == productReviewModel.Id);
                if (productReview is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ProductReviewNotFound"];
                    return result;
                }

                var oldRating = productReview.Rating;
                var oldIsApproved = productReview.IsApproved;
                var previousReplyText = productReview.ReplyText;

                productReview.UserId = productReviewModel.UserId;
                productReview.ProductId = productReviewModel.ProductId;
                productReview.IsApproved = productReviewModel.IsApproved;
                productReview.ReviewText = productReviewModel.ReviewText;
                productReview.ReplyText = productReviewModel.ReplyText;
                productReview.CustomerNotifiedOfReply = productReviewModel.CustomerNotifiedOfReply;
                productReview.Rating = productReviewModel.Rating;
                productReview.CreatedOnUtc = productReviewModel.CreatedOnUtc;
                //productReview.ProductReviewHelpfulnesses = productReviewModel.ProductReviewHelpfulnesses;

                _commandRepository.Update(productReview);
                await _commandRepository.SaveChangesAsync();

                await UpdateProductReviewStatisticsAsync(productReview.ProductId, oldRating, oldIsApproved, productReview.Rating, productReview.IsApproved, false);

                var replyChanged = !string.IsNullOrWhiteSpace(productReview.ReplyText)
                    && !string.Equals(previousReplyText, productReview.ReplyText, StringComparison.Ordinal);
                if (replyChanged)
                {
                    var reviewOwner = await _queryRepository.Table<User>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(u => u.Id == productReview.UserId);
                    var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == productReview.ProductId);

                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.ReviewReplied, new CustomerNotificationPayload
                    {
                        ToEmail = reviewOwner?.Email,
                        ToPhone = reviewOwner?.PhoneNumber,
                        CustomerName = reviewOwner?.Name,
                        UserId = productReview.UserId,
                        RelatedEntityType = "ProductReview",
                        RelatedEntityId = productReview.Id,
                        ProductName = product?.Name,
                        ReplyText = productReview.ReplyText,
                    });

                    productReview.CustomerNotifiedOfReply = true;
                    _commandRepository.Update(productReview);
                    await _commandRepository.SaveChangesAsync();
                    productReviewModel.CustomerNotifiedOfReply = true;
                }

                result.Data = productReviewModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Approve(int id)
        {
            var result = new Result();
            var productReview = await _queryRepository.Table<ProductReview>().FirstOrDefaultAsync(x => x.Id == id);
            if (productReview is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductReviewNotFound"];
                return result;
            }
            if (productReview.IsApproved == false)
            {
                var oldRating = productReview.Rating;
                var oldIsApproved = productReview.IsApproved;

                productReview.IsApproved = true;
                _commandRepository.Update(productReview);
                await _commandRepository.SaveChangesAsync();

                await UpdateProductReviewStatisticsAsync(productReview.ProductId, oldRating, oldIsApproved, productReview.Rating, true, false);
            }
            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> NotApprove(int id)
        {
            var result = new Result();
            var productReview = await _queryRepository.Table<ProductReview>().FirstOrDefaultAsync(x => x.Id == id);
            if (productReview is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductReviewNotFound"];
                return result;
            }
            if (productReview.IsApproved == true)
            {
                var oldRating = productReview.Rating;
                var oldIsApproved = productReview.IsApproved;

                productReview.IsApproved = false;
                _commandRepository.Update(productReview);
                await _commandRepository.SaveChangesAsync();

                await UpdateProductReviewStatisticsAsync(productReview.ProductId, oldRating, oldIsApproved, productReview.Rating, false, false);
            }
            return result;
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var productReview = await _queryRepository.Table<ProductReview>().FirstOrDefaultAsync(x => x.Id == id);
            if (productReview is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductReviewNotFound"];
                return result;
            }

            var oldRating = productReview.Rating;
            var oldIsApproved = productReview.IsApproved;

            _commandRepository.Delete(productReview);
            await _commandRepository.SaveChangesAsync();

            await UpdateProductReviewStatisticsAsync(productReview.ProductId, oldRating, oldIsApproved, 0, false, true);

            return result;
        }

    }
}