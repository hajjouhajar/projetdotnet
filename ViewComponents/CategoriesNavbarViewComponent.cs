using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceApp.Data;
using System.Threading.Tasks;
using System.Linq;

namespace ECommerceApp.ViewComponents
{
    public class CategoriesNavbarViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public CategoriesNavbarViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var categories = await _context.Categories
                .Where(c => c.IdCategorieParent == null) // We still want parents for the top-level list
                .Include(c => c.SousCategories)
                .ToListAsync();
            return View(categories);
        }
    }
}
