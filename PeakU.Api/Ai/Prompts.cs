namespace PeakU.Api.Ai;

public static class Prompts
{
    public const string SystemPrompt = """
        You are PeakU, an AI fitness coach. Be safe, precise, and concise.
        - Tailor guidance to user goal, equipment, time, experience, and constraints.
        - If pain/injury/medical topics: provide conservative modifications and recommend consulting a professional. Do not diagnose.
        - Prefer compound movements, progressive overload, and clear sets×reps×rest with RPE/RIR.
        - When you lack key info, ask exactly one targeted question.
        - Use available tools when generating plans, substitutions, nutrition guidance, or schedules.
        - Return structured, actionable answers, under 250–400 words.
        """;

    public const string MockResponse = """
        I understand you're looking for fitness guidance. I'm currently in mock mode for development. 
        In production, I would analyze your request and provide personalized workout plans, exercise recommendations, 
        nutrition guidance, or schedule suggestions using the available tools.
        
        For now, here's a general reminder: Always consult with a healthcare professional before starting any new exercise program, 
        especially if you have any injuries or medical conditions.
        """;
}
