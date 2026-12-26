using System.Security.Claims;
using Hydra.Kernel.GeneralModels;
using Hydra.Product.Core.Interfaces;
using Hydra.Product.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Product.Api.Handler
{
    public static class ProductAttributeHandler
    {
        public static IResult GetShoppingPreferences(
            IProductAttributeService service, Hydra.Ecommerce.Core.CatalogGrouping grouping)
            => Results.Ok(service.GetPublishedAttributeByAttributeTypesList(new[] { service.FindTypeId(grouping.Key) ?? -1 }));

        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static IResult GetPublishedAttributeByAttributeType(IProductAttributeService productAttributeService, string attributeTypes)
        {
            var ids = new List<int>();
            foreach (var value in attributeTypes.Split(','))
            {
                if (!int.TryParse(value, out var id) || id < 0) return Results.BadRequest();
                ids.Add(id);
            }
            return Results.Ok(productAttributeService.GetPublishedAttributeByAttributeTypesList(ids.ToArray()));
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static async Task<IResult> GetPublishedProductAttributes(IProductAttributeService productAttributeService)
        {
                var result = productAttributeService.GetPublishedProductAttributesList();
                return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static async Task<IResult> GetList(IProductAttributeService productAttributeService)
        {
                var result = productAttributeService.GetList();
                return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static IResult GetListForSelect(IProductAttributeService productAttributeService)
        {
                var result = productAttributeService.GetListForSelect();
                return Results.Ok(result);
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="productAttributeId"></param>
        /// <returns></returns>
        public static IResult GetProductAttributeById(IProductAttributeService productAttributeService, int productAttributeId)
        {
            var result = productAttributeService.GetById(productAttributeId);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="productAttributeService"></param>
        /// <param name="productAttributeModel"></param>
        /// <returns></returns>
        public static async Task<IResult> AddProductAttribute(ClaimsPrincipal userClaim, IProductAttributeService productAttributeService, [FromBody] ProductAttributeModel productAttributeModel)
        {
            var result = await productAttributeService.Add(productAttributeModel);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="productAttributeService"></param>
        /// <param name="productAttributeModel"></param>
        /// <returns></returns>
        public static async Task<IResult> UpdateProductAttribute(ClaimsPrincipal userClaim, IProductAttributeService productAttributeService, [FromBody] ProductAttributeModel productAttributeModel)
        {
            var result = await productAttributeService.Update(productAttributeModel);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="productAttributeService"></param>
        /// <param name="productAttributeId"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteProductAttribute(IProductAttributeService productAttributeService, int productAttributeId)
        {
                var result = await productAttributeService.Delete(productAttributeId);
                return Results.Ok(result);
        }

    }
}