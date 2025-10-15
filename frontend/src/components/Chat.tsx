import { useEffect, useMemo, useRef, useState } from "react";
import type { ChatMessage } from "../lib/types";
import { streamChat } from "../lib/streaming";
import MessageBubble from "./MessageBubble";
import QuickPrompts from "./QuickPrompts";

const DEMO_USER_ID = import.meta.env.VITE_DEMO_USER_ID as string;

export default function Chat() {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [input, setInput] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const endRef = useRef<HTMLDivElement | null>(null);
  const sendingRef = useRef(false);

  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages]);

  const canSend = useMemo(
    () => input.trim().length > 0 && !busy,
    [input, busy]
  );

  async function handleSend(text?: string) {
    if (sendingRef.current) return;

    const content = (text ?? input).trim();
    if (!content) return;

    sendingRef.current = true;
    setError(null);
    setBusy(true);
    setInput("");

    const userMsg: ChatMessage = {
      role: "user",
      content,
      createdAt: Date.now(),
    };
    setMessages((m) => [...m, userMsg, { role: "assistant", content: "" }]);

    try {
      const gen = streamChat({ userId: DEMO_USER_ID, message: content });
      for await (const chunk of gen) {
        setMessages((m) => {
          const copy = [...m];
          const last = copy[copy.length - 1];
          if (last?.role !== "assistant") return m;
          last.content += chunk;
          return copy;
        });
      }
    } catch (e: any) {
      setError(e?.message ?? "Unknown error");
      setMessages((m) => m.filter((_, i) => i < m.length - 1)); // drop the empty assistant placeholder
    } finally {
      setBusy(false);
      sendingRef.current = false;
    }
  }

  return (
    <div>
      <QuickPrompts onUse={(t) => handleSend(t)} />

      <div
        className="card"
        style={{ padding: 12, maxHeight: "60vh", overflowY: "auto" }}
      >
        {messages.length === 0 && (
          <div style={{ color: "#6b7a90" }}>
            Start the conversation or choose a quick prompt above.
          </div>
        )}
        {messages.map((msg, idx) => (
          <MessageBubble key={idx} msg={msg} />
        ))}
        <div ref={endRef} />
      </div>

      {error && (
        <div style={{ color: "#ef4444", marginTop: 8 }}>Error: {error}</div>
      )}

      <form
        onSubmit={(e) => {
          e.preventDefault();
          handleSend();
        }}
        style={{ display: "flex", gap: 8, marginTop: 10 }}
      >
        <input
          className="input"
          placeholder="Type your fitness question…"
          value={input}
          onChange={(e) => setInput(e.target.value)}
          disabled={busy}
        />
        <button className={`button primary`} disabled={!canSend} type="submit">
          {busy ? "Sending…" : "Send"}
        </button>
      </form>
    </div>
  );
}
