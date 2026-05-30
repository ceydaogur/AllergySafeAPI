using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AllergySafeAPI.Models
{
    [Table("user_allergies")]
    public class UserAllergy
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("allergy_id")]
        public int AllergyId { get; set; }
    }
}