import { Outlet, Link, useLocation } from "react-router-dom";

export default function App() {
  const location = useLocation();
  const isHomePage = location.pathname === "/";

  return (
    <div>
      <header
        style={{
          position: "sticky",
          top: 0,
          background: isHomePage ? "transparent" : "#fff",
          borderBottom: isHomePage ? "none" : "1px solid #e8eef6",
          zIndex: 10,
          transition: "all 0.3s ease",
        }}
      >
        <div
          className="container"
          style={{
            display: "flex",
            justifyContent: "space-between",
            alignItems: "center",
            padding: isHomePage ? "20px 0" : "16px 0",
          }}
        >
          <Link
            to="/"
            style={{
              fontWeight: 800,
              textDecoration: "none",
              fontSize: "1.5rem",
              color: isHomePage ? "white" : "#2d3748",
            }}
          >
            PeakU
          </Link>
          <nav style={{ display: "flex", gap: 12 }}>
            <Link
              to="/"
              className="button"
              style={{
                background: isHomePage
                  ? "rgba(255,255,255,0.2)"
                  : "transparent",
                color: isHomePage ? "white" : "#2d3748",
                border: isHomePage
                  ? "1px solid rgba(255,255,255,0.3)"
                  : "1px solid #e2e8f0",
              }}
            >
              Home
            </Link>
            <Link
              to="/chat"
              className="button primary"
              style={{
                background: isHomePage ? "#ff6b6b" : "#667eea",
                color: "white",
                border: "none",
              }}
            >
              Start Training
            </Link>
          </nav>
        </div>
      </header>
      <main
        style={{
          paddingTop: isHomePage ? 0 : 16,
          paddingBottom: isHomePage ? 0 : 24,
          minHeight: isHomePage ? "100vh" : "auto",
        }}
      >
        <Outlet />
      </main>
    </div>
  );
}
