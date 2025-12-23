using Microsoft.AspNetCore.Mvc;
using ECommerceApp.Data;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace ECommerceApp.ViewComponents
{
    public class AdminCategoriesSidebarViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        public AdminCategoriesSidebarViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Nom)
                .ToListAsync();

            return View(categories);
        }
    }
}
