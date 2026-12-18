using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Servisler;

namespace PatiKlinik.Controllers
{
    [Authorize]
    [ApiController]
    [Route("mcp")]
    public class McpController : ControllerBase
    {
        private readonly KlinikMcpServisi _mcpServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public McpController(KlinikMcpServisi mcpServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _mcpServisi = mcpServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        [HttpPost]
        public async Task<IActionResult> IstekIsle([FromBody] JsonElement istek)
        {
            var id = istek.TryGetProperty("id", out var idEl) ? idEl.Clone() : (object?)null;
            var method = istek.TryGetProperty("method", out var mEl) ? mEl.GetString() : null;

            if (string.IsNullOrWhiteSpace(method))
            {
                return BadRequest(new
                {
                    jsonrpc = "2.0",
                    id,
                    error = new { code = -32600, message = "Geçersiz JSON-RPC isteği." }
                });
            }

            try
            {
                switch (method)
                {
                    case "initialize":
                        return Ok(new
                        {
                            jsonrpc = "2.0",
                            id,
                            result = new
                            {
                                protocolVersion = "2024-11-05",
                                capabilities = new { tools = new { } },
                                serverInfo = new { name = "PatiKlinik-MCP", version = "1.0.0" }
                            }
                        });

                    case "tools/list":
                        return Ok(new
                        {
                            jsonrpc = "2.0",
                            id,
                            result = new { tools = _mcpServisi.AraclariListele() }
                        });

                    case "tools/call":
                        if (!istek.TryGetProperty("params", out var paramsEl) ||
                            !paramsEl.TryGetProperty("name", out var nameEl))
                        {
                            return BadRequest(new
                            {
                                jsonrpc = "2.0",
                                id,
                                error = new { code = -32602, message = "Araç adı (params.name) eksik." }
                            });
                        }

                        var aracAdi = nameEl.GetString()!;
                        JsonElement? argumanlar = paramsEl.TryGetProperty("arguments", out var argsEl)
                            ? argsEl
                            : null;

                        var kullaniciId = _kullaniciYoneticisi.GetUserId(User)!;
                        var adminMi = User.IsInRole("Admin");

                        var sonucMetni = await _mcpServisi.AracCalistirAsync(aracAdi, argumanlar, kullaniciId, adminMi);

                        return Ok(new
                        {
                            jsonrpc = "2.0",
                            id,
                            result = new
                            {
                                content = new[]
                                {
                                    new { type = "text", text = sonucMetni }
                                }
                            }
                        });

                    default:
                        return Ok(new
                        {
                            jsonrpc = "2.0",
                            id,
                            error = new { code = -32601, message = $"Desteklenmeyen metot: {method}" }
                        });
                }
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    jsonrpc = "2.0",
                    id,
                    error = new { code = -32603, message = ex.Message }
                });
            }
        }
    }
}