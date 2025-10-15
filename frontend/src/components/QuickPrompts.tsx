const PRESETS = [
  "I have 25 minutes, bands only, knee sore; goal strength maintenance.",
  "Suggest a 500-cal high-protein dinner.",
  "I can train Mon/Wed/Fri after 5pm MT.",
  "I have dumbbells only; build a 3-day full-body plan.",
];

export default function QuickPrompts({
  onUse,
}: {
  onUse: (text: string) => void;
}) {
  return (
    <div style={{ display: "flex", flexWrap: "wrap", gap: 8, marginBottom: 8 }}>
      {PRESETS.map((p) => (
        <button key={p} className="button" onClick={() => onUse(p)}>
          {p}
        </button>
      ))}
    </div>
  );
}
