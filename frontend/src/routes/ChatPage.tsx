import Chat from "../components/Chat";

export default function ChatPage() {
  return (
    <div>
      <div
        style={{
          background: "linear-gradient(135deg, #667eea 0%, #764ba2 100%)",
          color: "white",
          padding: "60px 0",
          textAlign: "center",
          marginBottom: "40px",
        }}
      >
        <div className="container">
          <h1
            style={{
              fontSize: "2.5rem",
              fontWeight: "700",
              margin: "0 0 15px 0",
            }}
          >
            AI Fitness Coach
          </h1>
          <p
            style={{
              fontSize: "1.1rem",
              margin: "0",
              opacity: "0.9",
            }}
          >
            Get personalized workout plans, nutrition guidance, and fitness
            coaching
          </p>
        </div>
      </div>

      <div className="container">
        <div
          className="card"
          style={{ padding: 24, maxWidth: "800px", margin: "0 auto" }}
        >
          <Chat />
        </div>
      </div>
    </div>
  );
}
