import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { genereraDiagnosforslag, hämtaDiagnosforslag } from '../../api/diagnosforslag';

// AI-formulär kopplat till backend (stub server-side). Terapeuten fyller i kontext;
// förslag hämtas och genereras via API — aldrig direkt mot extern AI från React.
export default function AiDiagnos({ konsultationId = 1, diagnosforslag: externaForslag }) {
  const qc = useQueryClient();
  const [ålder, setÅlder] = useState('');
  const [terapiTyp, setTerapiTyp] = useState('Individuell');
  const [symptom, setSymptom] = useState('');
  const [bakgrund, setBakgrund] = useState('');
  const [sparade, setSparade] = useState([]);
  const [avfärdadeIds, setAvfärdadeIds] = useState([]);
  const [genererar, setGenererar] = useState(false);
  const [genereraFel, setGenereraFel] = useState(null);

  const {
    data,
    isLoading,
    isError,
    error,
  } = useQuery({
    queryKey: ['diagnosforslag', konsultationId],
    queryFn: () => hämtaDiagnosforslag(konsultationId),
    enabled: !!konsultationId && externaForslag == null,
  });

  const kortNyckel = (f) => f.id ?? f.diagnos;
  const förslag = externaForslag ?? data ?? [];
  const sorterade = [...förslag]
    .sort((a, b) => b.sannolikhet - a.sannolikhet)
    .filter((f) => !avfärdadeIds.includes(kortNyckel(f)));

  const generera = async (e) => {
    e.preventDefault();
    setGenereraFel(null);
    setGenererar(true);
    try {
      await genereraDiagnosforslag(konsultationId);
      setAvfärdadeIds([]);
      await qc.invalidateQueries({ queryKey: ['diagnosforslag', konsultationId] });
    } catch (err) {
      setGenereraFel(
        err.response?.data?.message ||
          err.message ||
          'Kunde inte generera diagnosförslag.',
      );
    } finally {
      setGenererar(false);
    }
  };

  const spara = (f) => {
    setSparade((s) => [...s, f]);
  };

  const visaLaddning = externaForslag == null && isLoading;
  const visaHämtningsfel = externaForslag == null && isError;

  return (
    <div className="space-y-6 max-w-4xl">
      <header>
        <h1 className="text-2xl font-semibold text-happy-ink">AI-diagnos</h1>
        <p className="text-sm text-happy-ink/60 mt-1">
          AI:n är ett beslutsstöd — du som terapeut beslutar alltid. All input loggas
          för spårbarhet enligt klinikens rutiner.
        </p>
      </header>

      <p
        role="note"
        className="text-sm text-amber-900 bg-amber-50 border border-amber-200 rounded-lg px-4 py-3"
      >
        OBS: Detta är AI-baserat beslutsstöd. Terapeuten ansvarar alltid för diagnos och
        behandlingsbeslut.
      </p>

      <form onSubmit={generera} className="grid md:grid-cols-2 gap-4 bg-white border border-happy-light rounded-xl p-5">
        <label className="block">
          <span className="text-sm font-medium text-happy-ink">Klientens ålder</span>
          <input
            type="number"
            min={0}
            max={120}
            value={ålder}
            onChange={(e) => setÅlder(e.target.value)}
            className="mt-1 w-full rounded-md border border-happy-light px-3 py-2"
          />
        </label>
        <label className="block">
          <span className="text-sm font-medium text-happy-ink">Terapityp</span>
          <select
            value={terapiTyp}
            onChange={(e) => setTerapiTyp(e.target.value)}
            className="mt-1 w-full rounded-md border border-happy-light px-3 py-2"
          >
            <option>Individuell</option>
            <option>Par</option>
            <option>Familj</option>
            <option>Grupp</option>
            <option>Kris</option>
            <option>Beroende</option>
          </select>
        </label>
        <label className="md:col-span-2 block">
          <span className="text-sm font-medium text-happy-ink">Symptom</span>
          <textarea
            rows={3}
            required
            value={symptom}
            onChange={(e) => setSymptom(e.target.value)}
            className="mt-1 w-full rounded-md border border-happy-light px-3 py-2"
          />
        </label>
        <label className="md:col-span-2 block">
          <span className="text-sm font-medium text-happy-ink">Bakgrund</span>
          <textarea
            rows={3}
            value={bakgrund}
            onChange={(e) => setBakgrund(e.target.value)}
            className="mt-1 w-full rounded-md border border-happy-light px-3 py-2"
          />
        </label>
        <div className="md:col-span-2">
          <button
            type="submit"
            disabled={genererar}
            className="bg-happy text-white px-4 py-2 rounded-md hover:bg-happy-dark disabled:opacity-60"
          >
            {genererar ? 'Genererar…' : 'Generera förslag'}
          </button>
        </div>
      </form>

      {genereraFel && (
        <p className="text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg px-4 py-3">
          {genereraFel}
        </p>
      )}

      {visaLaddning && (
        <p className="text-sm text-happy-ink/60">Laddar diagnosförslag…</p>
      )}

      {visaHämtningsfel && (
        <p className="text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg px-4 py-3">
          Kunde inte hämta diagnosförslag. {error?.message || 'Försök igen senare.'}
        </p>
      )}

      {!visaLaddning && !visaHämtningsfel && sorterade.length > 0 && (
        <section className="space-y-3">
          <h2 className="text-lg font-medium text-happy-ink">Förslag från AI</h2>
          {sorterade.map((f) => (
            <article
              key={f.id ?? f.diagnos}
              className="bg-white border border-happy-light rounded-xl p-4 flex items-start justify-between gap-4"
            >
              <div>
                <div className="flex items-center gap-3 flex-wrap">
                  <span className="font-medium text-happy-ink">{f.diagnos}</span>
                  <span className="rounded-full px-2.5 py-0.5 text-xs font-medium bg-happy-light text-happy-dark">
                    {f.sannolikhet}%
                  </span>
                </div>
                <p className="text-sm text-happy-ink/70 mt-1">{f.motivering}</p>
                {f.rekommendation && (
                  <p className="text-sm text-happy-ink/70 italic mt-1">{f.rekommendation}</p>
                )}
              </div>
              <div className="flex flex-col gap-2 shrink-0">
                <button
                  type="button"
                  onClick={() => spara(f)}
                  className="text-sm px-3 py-1.5 rounded-md bg-happy text-white hover:bg-happy-dark"
                >
                  Spara som beslutsstöd
                </button>
                <button
                  type="button"
                  onClick={() =>
                    setAvfärdadeIds((ids) => [...ids, kortNyckel(f)])
                  }
                  className="text-sm px-3 py-1.5 rounded-md border border-happy-light text-happy-ink/70 hover:bg-happy-light"
                >
                  Avfärda
                </button>
              </div>
            </article>
          ))}
        </section>
      )}

      {!visaLaddning && !visaHämtningsfel && sorterade.length === 0 && (
        <p className="text-sm text-happy-ink/60">
          Inga diagnosförslag ännu. Klicka på &quot;Generera förslag&quot; för att skapa nya.
        </p>
      )}

      {sparade.length > 0 && (
        <section>
          <h3 className="text-sm font-medium text-happy-ink mb-2">Sparat som beslutsstöd</h3>
          <ul className="text-sm text-happy-ink/70 list-disc pl-5 space-y-1">
            {sparade.map((s, i) => (
              <li key={i}>{s.diagnos} — {s.sannolikhet}%</li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
}
