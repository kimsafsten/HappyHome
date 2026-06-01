import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { bokningApi } from '../../api/bokning';

const formatTid = (iso) =>
  new Date(iso).toLocaleString('sv-SE', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });

export default function BokningBekraftad() {
  const { bokningId } = useParams();

  const { data: bokning, isLoading, isError } = useQuery({
    queryKey: ['bokning', bokningId],
    queryFn: () => bokningApi.en(bokningId),
    enabled: !!bokningId,
  });

  if (isLoading) return <p className="text-happy-ink/60">Laddar bokningsdetaljer…</p>;
  if (isError || !bokning)
    return <p className="text-red-600">Kunde inte hämta bokningsinformation.</p>;

  const terapeut = bokning.tidslucka?.terapeut;

  return (
    <div className="max-w-lg space-y-6">
      <div className="flex items-center gap-3">
        <div className="rounded-full bg-green-100 p-3">
          <svg className="w-6 h-6 text-green-600" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7" />
          </svg>
        </div>
        <h1 className="text-2xl font-semibold text-happy-ink">Bokning bekräftad</h1>
      </div>

      <div className="bg-white border border-happy-light rounded-xl p-6 space-y-4">
        <div>
          <div className="text-xs uppercase tracking-wide text-happy-ink/40 mb-1">Terapityp</div>
          <div className="text-happy-ink font-medium">{bokning.terapiTyp}</div>
        </div>

        {terapeut && (
          <div>
            <div className="text-xs uppercase tracking-wide text-happy-ink/40 mb-1">Terapeut</div>
            <div className="text-happy-ink font-medium">
              {terapeut.förnamn} {terapeut.efternamn}
            </div>
            <div className="text-sm text-happy-ink/60">{terapeut.roll}</div>
          </div>
        )}

        {bokning.tidslucka && (
          <div>
            <div className="text-xs uppercase tracking-wide text-happy-ink/40 mb-1">Tid</div>
            <div className="text-happy-ink font-medium capitalize">
              {formatTid(bokning.tidslucka.start)}
            </div>
          </div>
        )}

        {bokning.anledningTillBesok && (
          <div>
            <div className="text-xs uppercase tracking-wide text-happy-ink/40 mb-1">Din anledning</div>
            <div className="text-happy-ink/70 italic">"{bokning.anledningTillBesok}"</div>
          </div>
        )}

        <div className="pt-2 border-t border-happy-light">
          <div className="text-xs text-happy-ink/40">Boknings-ID: #{bokning.id}</div>
        </div>
      </div>

      <div className="flex gap-3">
        <Link
          to="/mina-bokningar"
          className="flex-1 text-center bg-happy text-white px-4 py-2.5 rounded-md hover:bg-happy-dark"
        >
          Visa mina bokningar
        </Link>
        <Link
          to="/boka"
          className="flex-1 text-center border border-happy text-happy px-4 py-2.5 rounded-md hover:bg-happy-light"
        >
          Boka en till tid
        </Link>
      </div>
    </div>
  );
}
