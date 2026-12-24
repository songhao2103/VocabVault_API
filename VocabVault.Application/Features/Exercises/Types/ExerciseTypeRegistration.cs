using Microsoft.Extensions.DependencyInjection;

namespace VocabVault.Application.Features.Exercises.Types;

internal static class ExerciseTypeRegistration
{
    public static IServiceCollection AddExerciseTypes(this IServiceCollection services)
    {
        services.AddScoped<PracticeSentenceProvider>();
        services.AddScoped<SentenceGrader>();

        services.AddScoped<IExerciseType, FlashcardExercise>();
        services.AddScoped<IExerciseType, MeaningChoiceExercise>();
        services.AddScoped<IExerciseType, MatchPairsExercise>();
        services.AddScoped<IExerciseType, TypeWordExercise>();
        services.AddScoped<IExerciseType, DictationExercise>();
        services.AddScoped<IExerciseType, WordFormExercise>();
        services.AddScoped<IExerciseType, FillBlankExercise>();
        services.AddScoped<IExerciseType, TranslateSentenceExercise>();
        services.AddScoped<IExerciseType, MakeSentenceExercise>();
        return services;
    }
}
