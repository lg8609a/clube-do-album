using System.Security.Claims;
using ClubeDoAlbum.Api.Common;
using ClubeDoAlbum.Api.Data;
using ClubeDoAlbum.Api.DTOs;
using ClubeDoAlbum.Api.Models.Entities;
using ClubeDoAlbum.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ClubeDoAlbum.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ReviewsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Registra ou atualiza a nota (0-10) e o comentário de um amigo sobre um disco específico.
    /// Recalcula automaticamente a média do álbum.
    /// </summary>
    [HttpPost]
    [Authorize]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ReviewResponseDto>> CreateOrUpdateReview([FromBody] CreateReviewDto request)
    {
        if (request.Nota < 0m || request.Nota > 10m)
        {
            return BadRequest(new { message = "A nota deve estar entre 0.0 e 10.0." });
        }

        // Identidade sempre derivada estritamente do token JWT validado
        var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimUserId, out var userId))
        {
            return Unauthorized(new { message = "Sessão inválida. Faça login novamente." });
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return Unauthorized(new { message = "Usuário autenticado não encontrado." });
        }

        var album = await _context.Albums
            .Include(a => a.Edicao)
            .FirstOrDefaultAsync(a => a.Id == request.AlbumId);

        if (album == null)
        {
            return NotFound(new { message = "Álbum não encontrado." });
        }

        // Privilégio de administrador verificado exclusivamente no usuário autenticado no banco
        bool isCallerAdmin = user.IsAdmin;

        // Regra de Negócio - Lock de Avaliações em Semanas Encerradas:
        // 1. Se a semana já foi encerrada (album.Status == JaOuvido ou Edicao.Status == Finalizada):
        //    - Membros que JÁ AVALIARAM não podem mais alterar a nota ou comentário (403 Forbidden).
        //    - Membros que NÃO AVALIARAM têm UMA CHANCE ÚNICA retroativa de registrar sua nota (review == null).
        // 2. Administradores têm bypass para efetuar correções em notas seladas.
        bool semanaEncerrada = album.Status == AlbumStatus.JaOuvido || (album.Edicao != null && album.Edicao.Status == EdicaoStatus.Finalizada);

        // Verifica se o usuário já avaliou este álbum anteriormente (Upsert)
        var review = await _context.Avaliacoes
            .FirstOrDefaultAsync(av => av.AlbumId == request.AlbumId && av.UserId == userId);

        if (semanaEncerrada && review != null && !isCallerAdmin)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Esta semana temática já foi encerrada. As avaliações registradas estão seladas no histórico oficial do clube e não podem mais ser alteradas."
            });
        }

        List<string>? faixasSanitizadas = request.FaixasFavoritas?
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim())
            .Select(f => f.Length > 250 ? f[..250] : f)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(100)
            .ToList();

        if (review != null)
        {
            // Atualiza avaliação existente
            review.Nota = Math.Round(request.Nota, 1);
            review.Comentario = request.Comentario?.Trim();
            if (faixasSanitizadas != null)
            {
                review.FaixasFavoritas = faixasSanitizadas;
            }
            review.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            // Cria nova avaliação
            review = new Avaliacao
            {
                AlbumId = request.AlbumId,
                UserId = userId,
                Nota = Math.Round(request.Nota, 1),
                Comentario = request.Comentario?.Trim(),
                FaixasFavoritas = faixasSanitizadas ?? new List<string>(),
                CreatedAt = DateTime.UtcNow
            };
            _context.Avaliacoes.Add(review);
        }

        await _context.SaveChangesAsync();

        // Recalcula e sincroniza a média ponderada do álbum
        // Regra de Negócio: Notas do curador para o álbum que ele mesmo indicou têm peso 0.5 (metade).
        // Notas dos demais membros têm peso normal 1.0.
        var avaliacoesAlbum = await _context.Avaliacoes
            .Where(av => av.AlbumId == request.AlbumId)
            .Select(av => new { av.UserId, av.Nota })
            .ToListAsync();

        album.NotaMedia = CalculoNotaHelper.CalcularMediaPonderada(
            avaliacoesAlbum.Select(av => (av.UserId, av.Nota)),
            album.IndicadoPorUserId
        );
        await _context.SaveChangesAsync();

        var votosAtuais = await _context.AvaliacaoVotos
            .Where(v => v.AvaliacaoId == review.Id)
            .Select(v => v.Valor)
            .ToListAsync();

        var respostasAtuais = await _context.AvaliacaoRespostas
            .Where(r => r.AvaliacaoId == review.Id)
            .Include(r => r.User)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReviewReplyDto
            {
                Id = r.Id,
                AvaliacaoId = r.AvaliacaoId,
                Texto = r.Texto,
                CreatedAt = r.CreatedAt,
                Usuario = new UserDto
                {
                    Id = r.User.Id,
                    Nome = r.User.Nome,
                    Email = string.Empty,
                    AvatarUrl = r.User.AvatarUrl,
                    IsAdmin = r.User.IsAdmin
                }
            })
            .ToListAsync();

        return Ok(new ReviewResponseDto
        {
            Id = review.Id,
            AlbumId = review.AlbumId,
            Nota = review.Nota,
            Comentario = review.Comentario,
            FaixasFavoritas = review.FaixasFavoritas ?? new List<string>(),
            Upvotes = votosAtuais.Count(v => v == 1),
            Downvotes = votosAtuais.Count(v => v == -1),
            MeuVoto = 0, // usuário nunca vota na própria avaliação
            Respostas = respostasAtuais,
            CreatedAt = review.CreatedAt,
            UpdatedAt = review.UpdatedAt,
            Usuario = new UserDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = string.Empty,
                AvatarUrl = user.AvatarUrl,
                IsAdmin = user.IsAdmin
            }
        });
    }

    /// <summary>
    /// Retorna todas as avaliações de um álbum (incluindo votos e respostas).
    /// </summary>
    [HttpGet("album/{albumId:guid}")]
    public async Task<ActionResult<List<ReviewResponseDto>>> GetReviewsByAlbum(Guid albumId)
    {
        Guid? currentUserId = null;
        var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(claimUserId, out var parsedUserId))
        {
            currentUserId = parsedUserId;
        }

        var avaliacoes = await _context.Avaliacoes
            .Where(av => av.AlbumId == albumId)
            .Include(av => av.User)
            .Include(av => av.Votos)
            .Include(av => av.Respostas)
                .ThenInclude(r => r.User)
            .AsNoTracking()
            .AsSplitQuery()
            .OrderByDescending(av => av.CreatedAt)
            .ToListAsync();

        var reviews = avaliacoes.Select(av => new ReviewResponseDto
        {
            Id = av.Id,
            AlbumId = av.AlbumId,
            Nota = av.Nota,
            Comentario = av.Comentario,
            FaixasFavoritas = av.FaixasFavoritas ?? new List<string>(),
            Upvotes = av.Votos.Count(v => v.Valor == 1),
            Downvotes = av.Votos.Count(v => v.Valor == -1),
            MeuVoto = currentUserId.HasValue
                ? av.Votos.FirstOrDefault(v => v.UserId == currentUserId.Value)?.Valor ?? 0
                : 0,
            Respostas = av.Respostas
                .OrderBy(r => r.CreatedAt)
                .Select(r => new ReviewReplyDto
                {
                    Id = r.Id,
                    AvaliacaoId = r.AvaliacaoId,
                    Texto = r.Texto,
                    CreatedAt = r.CreatedAt,
                    Usuario = new UserDto
                    {
                        Id = r.User.Id,
                        Nome = r.User.Nome,
                        Email = string.Empty,
                        AvatarUrl = r.User.AvatarUrl,
                        IsAdmin = r.User.IsAdmin
                    }
                })
                .ToList(),
            CreatedAt = av.CreatedAt,
            UpdatedAt = av.UpdatedAt,
            Usuario = new UserDto
            {
                Id = av.User.Id,
                Nome = av.User.Nome,
                Email = string.Empty,
                AvatarUrl = av.User.AvatarUrl,
                IsAdmin = av.User.IsAdmin
            }
        }).ToList();

        return Ok(reviews);
    }

    /// <summary>
    /// Registra, alterna ou remove o voto (upvote = 1, downvote = -1) em uma avaliação de outro membro.
    /// Não é permitido votar na própria avaliação.
    /// </summary>
    [HttpPost("{reviewId:guid}/vote")]
    [Authorize]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<VoteReviewResponseDto>> VoteReview(Guid reviewId, [FromBody] VoteReviewDto request)
    {
        if (request.Valor is not (1 or -1))
        {
            return BadRequest(new { message = "Valor de voto inválido. Use 1 (upvote) ou -1 (downvote)." });
        }

        var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimUserId, out var userId))
        {
            return Unauthorized(new { message = "Sessão inválida. Faça login novamente." });
        }

        var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
        if (!userExists)
        {
            return Unauthorized(new { message = "Usuário autenticado não encontrado." });
        }

        var review = await _context.Avaliacoes.FindAsync(reviewId);
        if (review == null)
        {
            return NotFound(new { message = "Avaliação não encontrada." });
        }

        if (review.UserId == userId)
        {
            return BadRequest(new { message = "Você não pode votar na sua própria avaliação." });
        }

        var existingVote = await _context.AvaliacaoVotos
            .FirstOrDefaultAsync(v => v.AvaliacaoId == reviewId && v.UserId == userId);

        int meuVoto;
        if (existingVote == null)
        {
            _context.AvaliacaoVotos.Add(new AvaliacaoVoto
            {
                AvaliacaoId = reviewId,
                UserId = userId,
                Valor = (short)request.Valor,
                CreatedAt = DateTime.UtcNow
            });
            meuVoto = request.Valor;
        }
        else if (existingVote.Valor == request.Valor)
        {
            // Clicar no mesmo voto remove o voto (toggle)
            _context.AvaliacaoVotos.Remove(existingVote);
            meuVoto = 0;
        }
        else
        {
            // Troca de upvote para downvote ou vice-versa
            existingVote.Valor = (short)request.Valor;
            existingVote.UpdatedAt = DateTime.UtcNow;
            meuVoto = request.Valor;
        }

        await _context.SaveChangesAsync();

        var votos = await _context.AvaliacaoVotos
            .Where(v => v.AvaliacaoId == reviewId)
            .Select(v => v.Valor)
            .ToListAsync();

        return Ok(new VoteReviewResponseDto
        {
            AvaliacaoId = reviewId,
            Upvotes = votos.Count(v => v == 1),
            Downvotes = votos.Count(v => v == -1),
            MeuVoto = meuVoto
        });
    }

    /// <summary>
    /// Adiciona uma resposta em uma avaliação de um colega.
    /// </summary>
    [HttpPost("{reviewId:guid}/replies")]
    [Authorize]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ReviewReplyDto>> AddReply(Guid reviewId, [FromBody] CreateReviewReplyDto request)
    {
        var texto = request.Texto?.Trim();
        if (string.IsNullOrWhiteSpace(texto))
        {
            return BadRequest(new { message = "Escreva uma mensagem para responder." });
        }

        if (texto.Length > 1000)
        {
            return BadRequest(new { message = "A resposta deve ter no máximo 1000 caracteres." });
        }

        var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimUserId, out var userId))
        {
            return Unauthorized(new { message = "Sessão inválida. Faça login novamente." });
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return Unauthorized(new { message = "Usuário autenticado não encontrado." });
        }

        var reviewExists = await _context.Avaliacoes.AnyAsync(av => av.Id == reviewId);
        if (!reviewExists)
        {
            return NotFound(new { message = "Avaliação não encontrada." });
        }

        var reply = new AvaliacaoResposta
        {
            AvaliacaoId = reviewId,
            UserId = userId,
            Texto = texto,
            CreatedAt = DateTime.UtcNow
        };

        _context.AvaliacaoRespostas.Add(reply);
        await _context.SaveChangesAsync();

        return Ok(new ReviewReplyDto
        {
            Id = reply.Id,
            AvaliacaoId = reply.AvaliacaoId,
            Texto = reply.Texto,
            CreatedAt = reply.CreatedAt,
            Usuario = new UserDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = string.Empty,
                AvatarUrl = user.AvatarUrl,
                IsAdmin = user.IsAdmin
            }
        });
    }

    /// <summary>
    /// Exclui uma resposta de avaliação (apenas o autor da resposta ou administrador).
    /// </summary>
    [HttpDelete("replies/{replyId:guid}")]
    [Authorize]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> DeleteReply(Guid replyId)
    {
        var claimUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimUserId, out var userId))
        {
            return Unauthorized(new { message = "Sessão inválida. Faça login novamente." });
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return Unauthorized(new { message = "Usuário autenticado não encontrado." });
        }

        var reply = await _context.AvaliacaoRespostas.FindAsync(replyId);
        if (reply == null)
        {
            return NotFound(new { message = "Resposta não encontrada." });
        }

        if (reply.UserId != user.Id && !user.IsAdmin)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Apenas o autor da resposta ou um administrador pode excluí-la." });
        }

        _context.AvaliacaoRespostas.Remove(reply);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Retorna todas as avaliações feitas por um usuário específico, acompanhadas das informações do álbum.
    /// </summary>
    [HttpGet("user/{userId:guid}")]
    public async Task<ActionResult<List<UserReviewDetailDto>>> GetReviewsByUser(Guid userId)
    {
        var reviews = await _context.Avaliacoes
            .Where(av => av.UserId == userId)
            .Include(av => av.Album)
                .ThenInclude(a => a.Edicao)
            .OrderByDescending(av => av.CreatedAt)
            .Select(av => new UserReviewDetailDto
            {
                Id = av.Id,
                AlbumId = av.AlbumId,
                AlbumTitulo = av.Album.Titulo,
                AlbumArtista = av.Album.Artista,
                AlbumAnoLancamento = av.Album.AnoLancamento,
                AlbumCapaUrl = av.Album.CapaUrl,
                AlbumSpotifyUrl = av.Album.SpotifyUrl,
                AlbumNotaMedia = av.Album.NotaMedia,
                AlbumClassificacao = ClassificacaoNotaHelper.ObterClassificacao(av.Album.NotaMedia),
                AlbumStatus = (av.Album.Status == AlbumStatus.JaOuvido || (av.Album.Edicao != null && av.Album.Edicao.Status == EdicaoStatus.Finalizada))
                    ? AlbumStatus.JaOuvido.ToString()
                    : av.Album.Status.ToString(),
                Nota = av.Nota,
                Comentario = av.Comentario,
                FaixasFavoritas = av.FaixasFavoritas,
                CreatedAt = av.CreatedAt,
                UpdatedAt = av.UpdatedAt
            })
            .ToListAsync();

        return Ok(reviews);
    }
}
