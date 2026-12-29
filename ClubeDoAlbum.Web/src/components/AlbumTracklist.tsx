import React from 'react';
import { TrackItem } from '../types';
import { ListMusic, Clock, Music2, Star } from 'lucide-react';

interface AlbumTracklistProps {
  faixas?: TrackItem[];
  selectedTracks?: string[];
  onToggleTrack?: (trackTitle: string) => void;
  canToggle?: boolean;
  trackFavoriteCounts?: Record<string, number>;
}

export const AlbumTracklist: React.FC<AlbumTracklistProps> = ({
  faixas,
  selectedTracks = [],
  onToggleTrack,
  canToggle = false,
  trackFavoriteCounts = {},
}) => {
  if (!faixas || faixas.length === 0) {
    return null;
  }

  // Calcula tempo total do disco
  const totalMs = faixas.reduce((acc, f) => acc + (f.duracaoMs || 0), 0);
  const totalMinutos = Math.floor(totalMs / 60000);
  const totalSegundos = Math.floor((totalMs % 60000) / 1000);
  const tempoTotalFormatado = `${totalMinutos}m ${totalSegundos}s`;

  // Agrupa faixas por disco
  const discos = faixas.reduce<Record<number, TrackItem[]>>((acc, track) => {
    const d = track.discoNumero || 1;
    if (!acc[d]) acc[d] = [];
    acc[d].push(track);
    return acc;
  }, {});

  const totalDiscos = Object.keys(discos).length;
  const selectedSet = new Set(selectedTracks.map((t) => t.toLowerCase()));
  const maxVotes = Math.max(0, ...Object.values(trackFavoriteCounts));

  return (
    <div className="bg-black/30 border border-white/[0.06] rounded-2xl p-3.5 space-y-2 backdrop-blur-sm">
      {/* Header compacto */}
      <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] font-mono text-zinc-400 uppercase tracking-wider pb-1.5 border-b border-white/[0.06]">
        <div className="flex items-center gap-2 flex-wrap">
          <span className="flex items-center gap-1.5 font-bold text-zinc-300">
            <ListMusic className="w-3.5 h-3.5 text-rose-400" />
            <span>Faixas do Álbum ({faixas.length})</span>
          </span>
          {selectedTracks.length > 0 && (
            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-amber-500/15 border border-amber-500/30 text-amber-300 text-[9px] font-bold normal-case">
              <Star className="w-2.5 h-2.5 fill-amber-400 text-amber-400" />
              {selectedTracks.length} {selectedTracks.length === 1 ? 'favorita' : 'favoritas'}
            </span>
          )}
        </div>
        <div className="flex items-center gap-3">
          {canToggle && (
            <span className="text-[9px] text-amber-400/80 font-mono normal-case hidden sm:inline">
              Clique na ★ para favoritar
            </span>
          )}
          <span className="flex items-center gap-1 text-zinc-500 font-mono text-[10px]">
            <Clock className="w-3 h-3 text-zinc-600" />
            <span>{tempoTotalFormatado}</span>
          </span>
        </div>
      </div>

      {/* Lista de faixas com rolagem suave caso o álbum tenha muitas faixas */}
      <div className="max-h-52 overflow-y-auto space-y-0.5 pr-1 scrollbar-thin">
        {Object.entries(discos).map(([discoNum, faixasDoDisco]) => (
          <div key={discoNum} className="space-y-0.5">
            {totalDiscos > 1 && (
              <div className="text-[10px] font-mono font-bold uppercase tracking-wider text-rose-400/80 pt-1 pb-0.5 flex items-center gap-1">
                <Music2 className="w-2.5 h-2.5" /> Disco {discoNum}
              </div>
            )}

            {faixasDoDisco.map((faixa) => {
              const isSelected = selectedSet.has(faixa.titulo.toLowerCase());
              const voteCount = trackFavoriteCounts[faixa.titulo.toLowerCase()] || 0;
              const isTopVoted = voteCount > 0 && voteCount === maxVotes && maxVotes >= 2;

              return (
                <div
                  key={`${faixa.discoNumero}-${faixa.numero}`}
                  className={`flex items-center justify-between py-1 px-2 rounded-lg transition group text-xs border ${
                    isSelected
                      ? 'bg-amber-500/10 border-amber-500/25'
                      : 'border-transparent hover:bg-white/[0.04]'
                  }`}
                >
                  <div className="flex items-center gap-2 min-w-0 pr-3">
                    {canToggle ? (
                      <button
                        type="button"
                        onClick={() => onToggleTrack?.(faixa.titulo)}
                        className={`p-0.5 rounded-md transition cursor-pointer shrink-0 ${
                          isSelected
                            ? 'text-amber-400 hover:text-amber-300 scale-110'
                            : 'text-zinc-600 hover:text-amber-400'
                        }`}
                        title={
                          isSelected
                            ? `Remover "${faixa.titulo}" das favoritas`
                            : `Marcar "${faixa.titulo}" como favorita`
                        }
                        aria-label={
                          isSelected
                            ? `Remover ${faixa.titulo} das favoritas`
                            : `Marcar ${faixa.titulo} como favorita`
                        }
                      >
                        <Star
                          className={`w-3.5 h-3.5 transition ${
                            isSelected ? 'fill-amber-400 text-amber-400' : ''
                          }`}
                        />
                      </button>
                    ) : isSelected ? (
                      <Star
                        className="w-3.5 h-3.5 fill-amber-400 text-amber-400 shrink-0"
                        aria-label="Faixa favorita"
                      />
                    ) : null}

                    <span className="font-mono text-[11px] text-zinc-500 w-5 text-right shrink-0">
                      {String(faixa.numero).padStart(2, '0')}
                    </span>
                    <span
                      className={`transition truncate font-sans text-xs ${
                        isSelected
                          ? 'text-amber-200 font-medium'
                          : 'text-zinc-300 group-hover:text-white'
                      }`}
                    >
                      {faixa.titulo}
                    </span>
                    {faixa.explicit && (
                      <span className="text-[8px] font-mono font-bold bg-zinc-800 text-zinc-400 px-1 py-0.2 rounded border border-white/10 shrink-0">
                        E
                      </span>
                    )}
                  </div>

                  <div className="flex items-center gap-2 shrink-0">
                    {voteCount > 0 && (
                      <span
                        className={`inline-flex items-center gap-1 px-1.5 py-0.5 rounded-full font-mono text-[10px] font-bold tabular-nums border ${
                          isTopVoted
                            ? 'bg-amber-500/20 border-amber-400/50 text-amber-300 shadow-[0_0_8px_rgba(245,158,11,0.2)]'
                            : 'bg-white/[0.04] border-white/[0.08] text-zinc-400'
                        }`}
                        title={`${voteCount} ${
                          voteCount === 1 ? 'membro favoritou' : 'membros favoritaram'
                        } esta faixa${isTopVoted ? ' (Destaque da Galera!)' : ''}`}
                      >
                        <Star
                          className={`w-2.5 h-2.5 ${
                            isTopVoted ? 'fill-amber-400 text-amber-400' : 'fill-zinc-500 text-zinc-500'
                          }`}
                        />
                        {voteCount}
                      </span>
                    )}
                    <span className="font-mono text-[11px] text-zinc-500 tabular-nums">
                      {faixa.duracaoFormatada}
                    </span>
                  </div>
                </div>
              );
            })}
          </div>
        ))}
      </div>
    </div>
  );
};
