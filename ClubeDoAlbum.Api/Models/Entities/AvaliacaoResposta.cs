namespace ClubeDoAlbum.Api.Models.Entities;

public class AvaliacaoResposta
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AvaliacaoId { get; set; }
    public Avaliacao Avaliacao { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Texto { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
