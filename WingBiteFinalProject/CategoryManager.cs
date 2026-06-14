using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace WingBiteFinalProject
{
    public static class CategoryManager
    {
        private static string filePath = "categories.txt";
        public static List<string> CustomCategories = LoadCategoriesFromFile();

        private static List<string> LoadCategoriesFromFile()
        {
            if (File.Exists(filePath))
            {
                return new List<string>(File.ReadAllLines(filePath));
            }
            return new List<string> { "Wings", "Rice", "Drinks" }; // Default
        }

        public static void SaveCategory(string newCategory)
        {
            if (!CustomCategories.Contains(newCategory))
            {
                CustomCategories.Add(newCategory);
                File.WriteAllLines(filePath, CustomCategories);
            }
        }
    }
}
