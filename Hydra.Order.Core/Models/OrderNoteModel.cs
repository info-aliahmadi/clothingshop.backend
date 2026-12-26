using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Order.Core.Models
{
    public class OrderNoteModel
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.OrderNote)]
        public string Note { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int UserId { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int OrderId { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public bool IsRead { get; set; }


        /// <summary>
        /// When true, the note is visible to the customer on their order detail.
        /// </summary>
        public bool DisplayToCustomer { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public DateTime CreatedOnUtc { get; set; }


    }
}