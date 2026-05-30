using AllergySafeAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace AllergySafeAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Allergy> Allergies { get; set; }
        public DbSet<UserAllergy> UserAllergies { get; set; }
        public DbSet<ProductIngredient> ProductIngredients { get; set; }
        public DbSet<IngredientAllergyMap> IngredientAllergyMaps { get; set; }
        public DbSet<Product> Products { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IngredientAllergyMap>()
                .ToTable("ingredient_allergy_map");

            modelBuilder.Entity<IngredientAllergyMap>()
                .Property(x => x.Id)
                .HasColumnName("id");

            modelBuilder.Entity<IngredientAllergyMap>()
                .Property(x => x.IngredientName)
                .HasColumnName("ingredient_name");

            modelBuilder.Entity<IngredientAllergyMap>()
                .Property(x => x.AllergyId)
                .HasColumnName("allergy_id");



            modelBuilder.Entity<Product>()
                .ToTable("products");

            modelBuilder.Entity<Product>()
                .Property(x => x.Id)
                .HasColumnName("id");

            modelBuilder.Entity<Product>()
                .Property(x => x.UserId)
                .HasColumnName("user_id");

            modelBuilder.Entity<Product>()
                .Property(x => x.ProductName)
                .HasColumnName("product_name");

            modelBuilder.Entity<Product>()
                .Property(x => x.ImagePath)
                .HasColumnName("image_path");

            modelBuilder.Entity<Product>()
                .Property(x => x.ExtractedText)
                .HasColumnName("extracted_text");

            modelBuilder.Entity<Product>()
                .Property(x => x.CreatedAt)
                .HasColumnName("created_at");
        }
    }
}