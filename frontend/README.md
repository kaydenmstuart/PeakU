# PeakU Frontend

AI Personal Trainer Chat Interface built with React + TypeScript + Vite.

## Quick Start

1. Install dependencies:

   ```bash
   npm i
   ```

2. Start development server:

   ```bash
   npm run dev
   ```

3. Open http://localhost:5173 in your browser

## Requirements

- Backend running at `VITE_API_BASE` (default: http://localhost:5292)
- Node.js 18+ and npm

## Environment Variables

Copy `.env.example` to `.env` and configure:

- `VITE_API_BASE`: Backend API URL (default: http://localhost:5292)
- `VITE_DEMO_USER_ID`: Demo user ID for testing (default: demo-user-001)

## Features

- **Streaming Chat**: Real-time token-by-token response streaming
- **Quick Prompts**: Pre-built fitness questions for testing
- **Health Check**: Backend connectivity status
- **Error Handling**: Graceful error states and retry capabilities

## Scripts

- `npm run dev` - Start development server
- `npm run build` - Build for production
- `npm run preview` - Preview production build

## Testing Acceptance Criteria

1. **Health Check**: Home page shows "Backend reachable ✅"
2. **Streaming**: Chat responses stream token-by-token without freezing
3. **Tool Integration**: All 4 AI tools work end-to-end
4. **Error Handling**: Graceful handling when backend is down
