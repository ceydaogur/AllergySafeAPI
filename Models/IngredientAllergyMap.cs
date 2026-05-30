namespace AllergySafeAPI.Models
{
    public class IngredientAllergyMap
    {
        public int Id { get; set; }

        public string IngredientName { get; set; }

        public int AllergyId { get; set; }

        public Allergy Allergy { get; set; }
    }
}