using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System;

namespace ECommerceApp.Controllers
{
    public class ChatBotController : Controller
    {
        private readonly IConfiguration _configuration;

        public ChatBotController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        {
            var apiKey = _configuration["OpenAI:ApiKey"];

            // 👇 CORRECTION ICI : On utilise le nouveau modèle "Llama 3.3"
            var modelName = "llama-3.3-70b-versatile";

            var systemPrompt = "Tu es l'assistant de 'NatureBoutique'. Tu es expert en produits bio et huiles essentielles. " +
                               "Tu es gentil, court et tu parles français. N'invente pas de fausses informations.";

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var payload = new
                {
                    model = modelName,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = request.Message }
                    },
                    temperature = 0.7
                };

                var jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                try
                {
                    var response = await client.PostAsync("https://api.groq.com/openai/v1/chat/completions", content);
                    var responseString = await response.Content.ReadAsStringAsync();

                    using (JsonDocument doc = JsonDocument.Parse(responseString))
                    {
                        if (doc.RootElement.TryGetProperty("error", out var errorElement))
                        {
                            var msg = errorElement.GetProperty("message").GetString();
                            return Json(new { reply = "Erreur Groq : " + msg });
                        }

                        var reply = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                        return Json(new { reply });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { reply = "Erreur technique : " + ex.Message });
                }
            }
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; }
    }
}