namespace ClubeDoAlbum.Api.DTOs;

public class CreateReviewDto
{
    public Guid AlbumId { get; set; }
    public decimal Nota { get; set; } // 0.0 a 10.0
    public string? Comentario { get; set; }
    public List<string>? FaixasFavoritas { get; set; }
}

public class ReviewResponseDto
{
    public Guid Id { get; set; }
    public Guid AlbumId { get; set; }
    public decimal Nota { get; set; }
    public string? Comentario { get; set; }
    public List<string> FaixasFavoritas { get; set; } = new();
    public int Upvotes { get; set; }
    public int Downvotes { get; set; }
    public int MeuVoto { get; set; } // 1 = upvote, -1 = downvote, 0 = sem voto
    public List<ReviewReplyDto> Respostas { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public UserDto Usuario { get; set; } = null!;
}

public class ReviewReplyDto
{
    public Guid Id { get; set; }
    public Guid AvaliacaoId { get; set; }
    public string Texto { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public UserDto Usuario { get; set; } = null!;
}

public class CreateReviewReplyDto
{
    public string Texto { get; set; } = string.Empty;
}

public class VoteReviewDto
{
    public int Valor { get; set; } // 1 = upvote, -1 = downvote
}

public class VoteReviewResponseDto
{
    public Guid AvaliacaoId { get; set; }
    public int Upvotes { get; set; }
    public int Downvotes { get; set; }
    public int MeuVoto { get; set; }
}

public class UserReviewDetailDto
{
    public Guid Id { get; set; }
    public Guid AlbumId { get; set; }
    public string AlbumTitulo { get; set; } = string.Empty;
    public string AlbumArtista { get; set; } = string.Empty;
    public int? AlbumAnoLancamento { get; set; }
    public string? AlbumCapaUrl { get; set; }
    public string? AlbumSpotifyUrl { get; set; }
    public decimal AlbumNotaMedia { get; set; }
    public string AlbumClassificacao { get; set; } = string.Empty;
    public string AlbumStatus { get; set; } = string.Empty;
    public decimal Nota { get; set; }
    public string? Comentario { get; set; }
    public List<string> FaixasFavoritas { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
