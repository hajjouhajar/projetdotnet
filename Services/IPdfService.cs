using ECommerceApp.Models;

namespace ECommerceApp.Services
{
    public interface IPdfService
    {
        byte[] GenerateFacture(Commande commande);
        byte[] GenerateBordereau(Commande commande, string nomLivreur);
    }
}
