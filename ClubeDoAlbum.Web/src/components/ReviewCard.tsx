import React, { useState } from 'react';
import { Review, ReviewReply, User } from '../types';
import { reviewsApi } from '../services/api';
import { UserAvatar } from './UserAvatar';
import {
  Star,
  ThumbsUp,
  ThumbsDown,
  MessageCircle,
  Send,
  Trash2,
  X,
} from 'lucide-react';

interface ReviewCardProps {
  review: Review;
  currentUser: User | null;
  isCurator: boolean;
  onVoteUpdated: (reviewId: string, upvotes: number, downvotes: number, meuVoto: number) => void;
  onReplyAdded: (reviewId: string, reply: ReviewReply) => void;
  onReplyDeleted: (reviewId: string, replyId: string) => void;
}

export const ReviewCard: React.FC<ReviewCardProps> = ({
  review,
  currentUser,
  isCurator,
  onVoteUpdated,
  onReplyAdded,
  onReplyDeleted,
}) => {
  const [voting, setVoting] = useState(false);
  const [showReplyForm, setShowReplyForm] = useState(false);
  const [replyText, setReplyText] = useState('');
  const [submittingReply, setSubmittingReply] = useState(false);
  const [deletingReplyId, setDeletingReplyId] = useState<string | null>(null);

  const isOwnReview = !!currentUser && currentUser.id === review.usuario.id;
  const canVote = !!currentUser && !isOwnReview;
  const voteDisabledReason = !currentUser
    ? 'Faça login para votar'
    : isOwnReview
    ? 'Você não pode votar na sua própria avaliação'
    : undefined;

  const replies = review.respostas || [];

  const handleVote = async (valor: 1 | -1) => {
    if (!canVote || voting) return;
    setVoting(true);
    try {
      const res = await reviewsApi.voteReview(review.id, valor);
      onVoteUpdated(review.id, res.upvotes, res.downvotes, res.meuVoto);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Erro ao registrar voto.');
    } finally {
      setVoting(false);
    }
  };

  const handleReplySubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = replyText.trim();
    if (!trimmed || submittingReply) return;

    setSubmittingReply(true);
    try {
      const reply = await reviewsApi.addReply(review.id, trimmed);
      onReplyAdded(review.id, reply);
      setReplyText('');
      setShowReplyForm(false);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Erro ao enviar resposta.');
    } finally {
      setSubmittingReply(false);
    }
  };

  const handleDeleteReply = async (replyId: string) => {
    if (!window.confirm('Deseja excluir esta resposta?')) return;
    setDeletingReplyId(replyId);
    try {
      await reviewsApi.deleteReply(replyId);
      onReplyDeleted(review.id, replyId);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Erro ao excluir resposta.');
    } finally {
      setDeletingReplyId(null);
    }
  };

  return (
    <div className="glass-panel rounded-2xl p-5 space-y-4 flex flex-col justify-between border border-white/[0.06]">
      <div className="space-y-3">
        {/* Header: autor, badge curador, nota */}
        <div className="flex items-center justify-between gap-3">
          <div className="flex items-center gap-3 min-w-0">
            <UserAvatar
              name={review.usuario.nome}
              avatarUrl={review.usuario.avatarUrl}
              size="sm"
              className="!rounded-full border border-white/10 shrink-0"
            />
            <div className="min-w-0">
              <div className="flex items-center gap-2 flex-wrap">
                <p className="font-bold text-xs text-white leading-tight truncate">
                  {review.usuario.nome}
                </p>
                {isCurator && (
                  <span
                    className="text-[9px] font-mono px-2 py-0.5 rounded-full bg-rose-950/70 border border-rose-500/40 text-rose-300 font-bold flex items-center gap-1 shrink-0"
                    title="Como este álbum foi indicado por este curador, sua nota possui peso 0.5 (metade) no cálculo da média final."
                  >
                    <span>Curador</span>
                    <span className="text-zinc-500">•</span>
                    <span className="text-amber-400">Peso 0.5</span>
                  </span>
                )}
              </div>
              <p className="text-[10px] text-zinc-500 font-mono">
                {new Date(review.createdAt).toLocaleDateString('pt-BR')}
              </p>
            </div>
          </div>

          <div className="flex items-center gap-1.5 bg-black/60 border border-white/10 px-3 py-1 rounded-xl shrink-0">
            <Star className="w-3.5 h-3.5 text-amber-400 fill-amber-400" />
            <span className="font-mono font-bold text-sm text-white tabular-nums">
              {review.nota.toFixed(1)}
            </span>
          </div>
        </div>

        {/* Faixas favoritas */}
        {review.faixasFavoritas && review.faixasFavoritas.length > 0 && (
          <div className="flex flex-wrap gap-1.5 pt-0.5">
            {review.faixasFavoritas.map((track) => (
              <span
                key={track}
                className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-amber-500/15 border border-amber-500/30 text-amber-200 text-[10px] font-mono font-semibold"
              >
                <Star className="w-2.5 h-2.5 fill-amber-400 text-amber-400 shrink-0" />
                {track}
              </span>
            ))}
          </div>
        )}

        {/* Comentário / Resenha */}
        {review.comentario ? (
          <p className="text-xs text-zinc-300 leading-relaxed font-sans pt-1 whitespace-pre-line break-words">
            "{review.comentario}"
          </p>
        ) : (
          <p className="text-[11px] text-zinc-600 italic font-mono">Sem resenha escrita.</p>
        )}
      </div>

      {/* Rodapé: Upvote / Downvote / Responder + Thread de Respostas */}
      <div className="space-y-3 pt-3 border-t border-white/[0.06]">
        <div className="flex items-center justify-between gap-2 flex-wrap">
          {/* Votos */}
          <div className="flex items-center gap-1.5">
            <button
              type="button"
              disabled={!canVote || voting}
              onClick={() => handleVote(1)}
              title={voteDisabledReason || (review.meuVoto === 1 ? 'Remover upvote' : 'Dar upvote')}
              className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg font-mono text-[11px] font-bold border transition ${
                review.meuVoto === 1
                  ? 'bg-emerald-500/20 border-emerald-500/50 text-emerald-300 shadow-[0_0_10px_rgba(16,185,129,0.15)]'
                  : 'bg-white/[0.03] border-white/[0.08] text-zinc-400'
              } ${
                canVote
                  ? 'hover:border-emerald-500/40 hover:text-emerald-300 cursor-pointer'
                  : 'opacity-50 cursor-not-allowed'
              }`}
            >
              <ThumbsUp className={`w-3 h-3 ${review.meuVoto === 1 ? 'fill-emerald-400' : ''}`} />
              <span className="tabular-nums">{review.upvotes || 0}</span>
            </button>

            <button
              type="button"
              disabled={!canVote || voting}
              onClick={() => handleVote(-1)}
              title={voteDisabledReason || (review.meuVoto === -1 ? 'Remover downvote' : 'Dar downvote')}
              className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg font-mono text-[11px] font-bold border transition ${
                review.meuVoto === -1
                  ? 'bg-rose-500/20 border-rose-500/50 text-rose-300 shadow-[0_0_10px_rgba(244,63,94,0.15)]'
                  : 'bg-white/[0.03] border-white/[0.08] text-zinc-400'
              } ${
                canVote
                  ? 'hover:border-rose-500/40 hover:text-rose-300 cursor-pointer'
                  : 'opacity-50 cursor-not-allowed'
              }`}
            >
              <ThumbsDown className={`w-3 h-3 ${review.meuVoto === -1 ? 'fill-rose-400' : ''}`} />
              <span className="tabular-nums">{review.downvotes || 0}</span>
            </button>
          </div>

          {/* Botão Responder */}
          {currentUser ? (
            <button
              type="button"
              onClick={() => setShowReplyForm((prev) => !prev)}
              className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-white/[0.03] hover:bg-white/[0.07] border border-white/[0.08] hover:border-rose-500/40 text-zinc-400 hover:text-zinc-200 font-mono text-[11px] font-semibold transition cursor-pointer"
            >
              <MessageCircle className="w-3 h-3 text-rose-400" />
              <span>
                {replies.length > 0
                  ? `${replies.length} ${replies.length === 1 ? 'resposta' : 'respostas'} • Responder`
                  : 'Responder'}
              </span>
            </button>
          ) : (
            <span className="inline-flex items-center gap-1.5 text-[10px] font-mono text-zinc-500">
              <MessageCircle className="w-3 h-3" />
              {replies.length > 0
                ? `${replies.length} ${replies.length === 1 ? 'resposta' : 'respostas'}`
                : 'Entre para responder'}
            </span>
          )}
        </div>

        {/* Lista de Respostas */}
        {replies.length > 0 && (
          <div className="space-y-2 max-h-60 overflow-y-auto pr-1 scrollbar-thin pt-1">
            {replies.map((reply) => {
              const canDelete =
                !!currentUser && (currentUser.isAdmin || currentUser.id === reply.usuario.id);

              return (
                <div
                  key={reply.id}
                  className="bg-black/35 border border-white/[0.05] rounded-xl p-3 space-y-1.5"
                >
                  <div className="flex items-center justify-between gap-2">
                    <div className="flex items-center gap-2 min-w-0">
                      <UserAvatar
                        name={reply.usuario.nome}
                        avatarUrl={reply.usuario.avatarUrl}
                        size="xs"
                        className="!w-5 !h-5 !rounded-full border border-white/10 shrink-0"
                      />
                      <span className="text-[11px] font-bold text-zinc-200 truncate">
                        {reply.usuario.nome}
                      </span>
                      <span className="text-[9px] font-mono text-zinc-500 shrink-0">
                        {new Date(reply.createdAt).toLocaleDateString('pt-BR')}
                      </span>
                    </div>

                    {canDelete && (
                      <button
                        type="button"
                        onClick={() => handleDeleteReply(reply.id)}
                        disabled={deletingReplyId === reply.id}
                        title="Excluir resposta"
                        className="text-zinc-500 hover:text-rose-400 transition cursor-pointer disabled:opacity-40 p-0.5"
                      >
                        <Trash2 className="w-3 h-3" />
                      </button>
                    )}
                  </div>
                  <p className="text-[11px] text-zinc-300 font-sans leading-relaxed whitespace-pre-line break-words pl-7">
                    {reply.texto}
                  </p>
                </div>
              );
            })}
          </div>
        )}

        {/* Formulário inline de resposta */}
        {showReplyForm && currentUser && (
          <form onSubmit={handleReplySubmit} className="space-y-2 pt-1">
            <textarea
              rows={2}
              maxLength={1000}
              placeholder={`Responder a avaliação de ${review.usuario.nome}...`}
              value={replyText}
              onChange={(e) => setReplyText(e.target.value)}
              className="w-full bg-zinc-950/70 border border-white/[0.08] rounded-xl p-2.5 text-xs text-zinc-100 placeholder-zinc-500 focus:outline-none focus:border-rose-500/60 transition resize-none font-sans"
              autoFocus
            />
            <div className="flex items-center justify-between gap-2">
              <span className="text-[10px] font-mono text-zinc-500">
                {replyText.length}/1000
              </span>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => {
                    setShowReplyForm(false);
                    setReplyText('');
                  }}
                  className="px-2.5 py-1 text-[11px] font-mono text-zinc-400 hover:text-white inline-flex items-center gap-1 cursor-pointer"
                >
                  <X className="w-3 h-3" />
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={!replyText.trim() || submittingReply}
                  className="glass-button-primary px-3.5 py-1 rounded-lg text-white font-mono font-bold text-[11px] uppercase tracking-wider inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-40"
                >
                  <Send className="w-3 h-3" />
                  {submittingReply ? 'Enviando...' : 'Enviar'}
                </button>
              </div>
            </div>
          </form>
        )}
      </div>
    </div>
  );
};
