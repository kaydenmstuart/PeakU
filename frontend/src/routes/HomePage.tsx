import { useEffect, useState } from "react";
import { healthCheck } from "../lib/api";
import { Link } from "react-router-dom";

export default function HomePage() {
  const [ok, setOk] = useState<boolean | null>(null);
  useEffect(() => {
    healthCheck()
      .then(setOk)
      .catch(() => setOk(false));
  }, []);

  return (
    <div>
      {/* Hero Section */}
      <section
        style={{
          background: "linear-gradient(135deg, #667eea 0%, #764ba2 100%)",
          color: "white",
          padding: "80px 0",
          textAlign: "center",
          marginBottom: "60px",
        }}
      >
        <div className="container">
          <h1
            style={{
              fontSize: "3.5rem",
              fontWeight: "800",
              margin: "0 0 20px 0",
              lineHeight: "1.2",
            }}
          >
            Your AI Personal Trainer
          </h1>
          <p
            style={{
              fontSize: "1.3rem",
              margin: "0 0 40px 0",
              opacity: "0.9",
              maxWidth: "600px",
              margin: "0 auto 40px auto",
            }}
          >
            Get personalized workout plans, nutrition guidance, and fitness
            coaching powered by AI. Achieve your goals with expert-level
            guidance available 24/7.
          </p>
          <div
            style={{
              display: "flex",
              gap: "20px",
              justifyContent: "center",
              flexWrap: "wrap",
            }}
          >
            <Link
              to="/chat"
              className="button primary"
              style={{
                fontSize: "1.2rem",
                padding: "15px 30px",
                background: "#ff6b6b",
                border: "none",
                borderRadius: "8px",
                textDecoration: "none",
                fontWeight: "600",
              }}
            >
              Start Training Now
            </Link>
            <button
              style={{
                fontSize: "1.2rem",
                padding: "15px 30px",
                background: "transparent",
                border: "2px solid white",
                borderRadius: "8px",
                color: "white",
                cursor: "pointer",
                fontWeight: "600",
              }}
            >
              Watch Demo
            </button>
          </div>
        </div>
      </section>

      {/* Features Section */}
      <section style={{ padding: "80px 0", background: "#f8fafc" }}>
        <div className="container">
          <h2
            style={{
              textAlign: "center",
              fontSize: "2.5rem",
              marginBottom: "60px",
              color: "#2d3748",
            }}
          >
            Why Choose PeakU?
          </h2>
          <div
            style={{
              display: "grid",
              gridTemplateColumns: "repeat(auto-fit, minmax(300px, 1fr))",
              gap: "40px",
            }}
          >
            <div style={{ textAlign: "center", padding: "30px" }}>
              <div
                style={{
                  width: "80px",
                  height: "80px",
                  background: "linear-gradient(135deg, #667eea, #764ba2)",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontSize: "2rem",
                }}
              >
                🏋️
              </div>
              <h3
                style={{
                  fontSize: "1.5rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Personalized Workouts
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                Get custom workout plans tailored to your goals, equipment,
                schedule, and fitness level.
              </p>
            </div>

            <div style={{ textAlign: "center", padding: "30px" }}>
              <div
                style={{
                  width: "80px",
                  height: "80px",
                  background: "linear-gradient(135deg, #667eea, #764ba2)",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontSize: "2rem",
                }}
              >
                🍎
              </div>
              <h3
                style={{
                  fontSize: "1.5rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Nutrition Guidance
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                Receive meal suggestions and nutrition advice that align with
                your fitness goals and dietary preferences.
              </p>
            </div>

            <div style={{ textAlign: "center", padding: "30px" }}>
              <div
                style={{
                  width: "80px",
                  height: "80px",
                  background: "linear-gradient(135deg, #667eea, #764ba2)",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontSize: "2rem",
                }}
              >
                ⏰
              </div>
              <h3
                style={{
                  fontSize: "1.5rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Smart Scheduling
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                AI-powered scheduling that fits your lifestyle and optimizes
                your workout timing.
              </p>
            </div>
          </div>
        </div>
      </section>

      {/* How It Works Section */}
      <section style={{ padding: "80px 0" }}>
        <div className="container">
          <h2
            style={{
              textAlign: "center",
              fontSize: "2.5rem",
              marginBottom: "60px",
              color: "#2d3748",
            }}
          >
            How It Works
          </h2>
          <div
            style={{
              display: "grid",
              gridTemplateColumns: "repeat(auto-fit, minmax(250px, 1fr))",
              gap: "40px",
              alignItems: "center",
            }}
          >
            <div style={{ textAlign: "center" }}>
              <div
                style={{
                  width: "60px",
                  height: "60px",
                  background: "#667eea",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  color: "white",
                  fontSize: "1.5rem",
                  fontWeight: "bold",
                }}
              >
                1
              </div>
              <h3
                style={{
                  fontSize: "1.3rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Tell Us About Yourself
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                Share your fitness goals, experience level, available equipment,
                and time constraints.
              </p>
            </div>

            <div style={{ textAlign: "center" }}>
              <div
                style={{
                  width: "60px",
                  height: "60px",
                  background: "#667eea",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  color: "white",
                  fontSize: "1.5rem",
                  fontWeight: "bold",
                }}
              >
                2
              </div>
              <h3
                style={{
                  fontSize: "1.3rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Get Your Plan
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                Receive a personalized workout plan with exercises, sets, reps,
                and rest periods.
              </p>
            </div>

            <div style={{ textAlign: "center" }}>
              <div
                style={{
                  width: "60px",
                  height: "60px",
                  background: "#667eea",
                  borderRadius: "50%",
                  margin: "0 auto 20px auto",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  color: "white",
                  fontSize: "1.5rem",
                  fontWeight: "bold",
                }}
              >
                3
              </div>
              <h3
                style={{
                  fontSize: "1.3rem",
                  marginBottom: "15px",
                  color: "#2d3748",
                }}
              >
                Track & Adjust
              </h3>
              <p style={{ color: "#718096", lineHeight: "1.6" }}>
                Monitor your progress and get real-time adjustments to keep you
                on track.
              </p>
            </div>
          </div>
        </div>
      </section>

      {/* CTA Section */}
      <section
        style={{
          background: "linear-gradient(135deg, #667eea 0%, #764ba2 100%)",
          color: "white",
          padding: "80px 0",
          textAlign: "center",
        }}
      >
        <div className="container">
          <h2
            style={{
              fontSize: "2.5rem",
              marginBottom: "20px",
              fontWeight: "700",
            }}
          >
            Ready to Transform Your Fitness?
          </h2>
          <p
            style={{
              fontSize: "1.2rem",
              marginBottom: "40px",
              opacity: "0.9",
            }}
          >
            Join thousands of users who have achieved their fitness goals with
            PeakU's AI coaching.
          </p>
          <Link
            to="/chat"
            className="button primary"
            style={{
              fontSize: "1.3rem",
              padding: "18px 40px",
              background: "#ff6b6b",
              border: "none",
              borderRadius: "8px",
              textDecoration: "none",
              fontWeight: "600",
              display: "inline-block",
            }}
          >
            Start Your Journey Today
          </Link>
        </div>
      </section>

      {/* Status Section */}
      <section style={{ padding: "40px 0", background: "#f8fafc" }}>
        <div className="container">
          <div
            style={{
              textAlign: "center",
              padding: "20px",
              background: "white",
              borderRadius: "8px",
              boxShadow: "0 2px 4px rgba(0,0,0,0.1)",
            }}
          >
            <p style={{ margin: "0", color: "#718096" }}>
              System Status:{" "}
        {ok === null
          ? "Checking..."
          : ok
                ? "✅ All systems operational"
                : "❌ Backend connection issue"}
            </p>
          </div>
        </div>
      </section>
    </div>
  );
}
