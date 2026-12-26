using Hydra.Ecommerce.Core.Domain;
using Hydra.FileStorage.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Product.Core.Models
{
    public class ManufacturerDisplayModel
    {
        public ManufacturerDisplayModel()
        {

        }
        public ManufacturerDisplayModel(Manufacturer? manufacturer)
        {
            if (manufacturer != null)
            {
                Id = manufacturer.Id;
                Name = manufacturer.Name;
                Description = manufacturer.Description;
                //MetaDescription = manufacturer.MetaDescription;
                //MetaKeywords = manufacturer.MetaKeywords;
                //MetaTitle = manufacturer.MetaTitle;
                //DisplayOrder = manufacturer.DisplayOrder;
                //ImagePreview = new FileStorage.Core.Models.FileUploadModel(manufacturer?.ImagePreview);
            }

        }
        /// <summary>
        /// 
        /// </summary>
        public int Id { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string Name { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string MetaKeywords { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string MetaTitle { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string Description { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string MetaDescription { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public FileUploadModel? ImagePreview { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public int ProductsCount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public int Discounts { get; set; }

    }
}