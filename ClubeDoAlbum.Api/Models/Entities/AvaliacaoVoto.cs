namespace ClubeDoAlbum.Api.Models.Entities;

public class AvaliacaoVoto
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AvaliacaoId { get; set; }
    public Avaliacao Avaliacao { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>
    /// 1 = Upvote, -1 = Downvote.
    /// </summary>
    public short Valor { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
