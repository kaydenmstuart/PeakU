import type { ChatMessage } from "../lib/types";

export default function MessageBubble({ msg }: { msg: ChatMessage }) {
  const isUser = msg.role === "user";
  return (
    <div
      style={{
        display: "flex",
        justifyContent: isUser ? "flex-end" : "flex-start",
      }}
    >
      <div
        className="card"
        style={{
          maxWidth: "75%",
          padding: "10px 12px",
          margin: "6px 0",
          background: isUser
            ? "linear-gradient(135deg,#12b886,#3b82f6)"
            : "#fff",
          color: isUser ? "#fff" : "inherit",
          borderColor: isUser ? "transparent" : "#e8eef6",
        }}
      >
        <div style={{ whiteSpace: "pre-wrap" }}>{msg.content || " "}</div>
      </div>
    </div>
  );
}
