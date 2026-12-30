using System.Text.Json;
using CupidLearn.Application.Abstractions;
using CupidLearn.Application.Contracts.Content;
using CupidLearn.Application.Exceptions;
using CupidLearn.Domain.Content;
using CupidLearn.Infrastructure.Caching;
using CupidLearn.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CupidLearn.Infrastructure.Services;

public class ContentQueryService(AppDbContext db, ContentCacheManager contentCache) : IContentQueryService
{
    public Task<List<ActivityTypeResponse>> ListActivityTypesAsync(CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync("content:activity-types", async () =>
        {
            var types = await db.ActivityTypes.AsNoTracking().OrderBy(x => x.DisplayName).ToListAsync(ct);
            return types.Select(ToActivityTypeResponse).ToList();
        });
    }

    public Task<List<LevelResponse>> ListLevelsAsync(string? language, CancellationToken ct)
    {
        var normalizedLang = string.IsNullOrWhiteSpace(language) ? "all" : language.Trim();
        return contentCache.GetOrCreateAsync($"content:levels:{normalizedLang}", async () =>
        {
            var query = db.Levels.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(language))
            {
                var lang = language.Trim();
                query = query.Where(x => x.Language == lang);
            }

            var levels = await query.OrderBy(x => x.Name).ToListAsync(ct);
            return levels.Select(x => new LevelResponse(x.Id, x.Language, x.Name)).ToList();
        });
    }

    public async Task<LevelResponse> GetLevelByIdAsync(Guid levelId, CancellationToken ct)
    {
        var level = await db.Levels.AsNoTracking().FirstOrDefaultAsync(x => x.Id == levelId, ct);
        if (level == null)
        {
            throw new NotFoundException("Level not found");
        }

        return new LevelResponse(level.Id, level.Language, level.Name);
    }

    public Task<List<ModuleResponse>> ListModulesByLevelAsync(Guid levelId, CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync($"content:modules:{levelId}", async () =>
        {
            var levelExists = await db.Levels.AsNoTracking().AnyAsync(x => x.Id == levelId, ct);
            if (!levelExists)
            {
                throw new NotFoundException("Level not found");
            }

            var modules = await db.Modules.AsNoTracking().Where(x => x.LevelId == levelId).OrderBy(x => x.OrderIndex).ToListAsync(ct);
            return modules.Select(x => new ModuleResponse(x.Id, x.LevelId, x.Name, x.OrderIndex)).ToList();
        });
    }

    public async Task<ModuleResponse> GetModuleByIdAsync(Guid moduleId, CancellationToken ct)
    {
        var module = await db.Modules.AsNoTracking().FirstOrDefaultAsync(x => x.Id == moduleId, ct);
        if (module == null)
        {
            throw new NotFoundException("Module not found");
        }

        return new ModuleResponse(module.Id, module.LevelId, module.Name, module.OrderIndex);
    }

    public Task<List<LessonResponse>> ListLessonsByModuleAsync(Guid moduleId, CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync($"content:lessons:{moduleId}", async () =>
        {
            var moduleExists = await db.Modules.AsNoTracking().AnyAsync(x => x.Id == moduleId, ct);
            if (!moduleExists)
            {
                throw new NotFoundException("Module not found");
            }

            var lessons = await db.Lessons.AsNoTracking().Where(x => x.ModuleId == moduleId).OrderBy(x => x.OrderIndex).ToListAsync(ct);
            return lessons.Select(ToLessonResponse).ToList();
        });
    }

    public async Task<LessonResponse> GetLessonByIdAsync(Guid lessonId, CancellationToken ct)
    {
        var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == lessonId, ct);
        if (lesson == null)
        {
            throw new NotFoundException("Lesson not found");
        }

        return ToLessonResponse(lesson);
    }

    public Task<List<ActivityResponse>> ListActivitiesByLessonAsync(Guid lessonId, CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync($"content:activities:{lessonId}", async () =>
        {
            var lessonExists = await db.Lessons.AsNoTracking().AnyAsync(x => x.Id == lessonId, ct);
            if (!lessonExists)
            {
                throw new NotFoundException("Lesson not found");
            }

            var activities = await db.LessonActivities.AsNoTracking().Where(x => x.LessonId == lessonId).OrderBy(x => x.OrderIndex).ToListAsync(ct);
            return activities.Select(ToActivityResponse).ToList();
        });
    }

    public async Task<ActivityResponse> GetActivityByIdAsync(Guid activityId, CancellationToken ct)
    {
        var activity = await db.LessonActivities.AsNoTracking().FirstOrDefaultAsync(x => x.Id == activityId, ct);
        if (activity == null)
        {
            throw new NotFoundException("Activity not found");
        }

        return ToActivityResponse(activity);
    }

    public Task<List<QuizResponse>> ListQuizzesByLessonAsync(Guid lessonId, CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync($"content:quizzes:{lessonId}", async () =>
        {
            var lessonExists = await db.Lessons.AsNoTracking().AnyAsync(x => x.Id == lessonId, ct);
            if (!lessonExists)
            {
                throw new NotFoundException("Lesson not found");
            }

            var quizzes = await db.Quizzes.AsNoTracking().Where(x => x.LessonId == lessonId).OrderBy(x => x.Title).ToListAsync(ct);
            return quizzes.Select(x => new QuizResponse(x.Id, x.LessonId, x.Title)).ToList();
        });
    }

    public Task<List<QuizQuestionResponse>> ListQuestionsByQuizAsync(Guid quizId, CancellationToken ct)
    {
        return contentCache.GetOrCreateAsync($"content:quiz-questions:{quizId}", async () =>
        {
            var quizExists = await db.Quizzes.AsNoTracking().AnyAsync(x => x.Id == quizId, ct);
            if (!quizExists)
            {
                throw new NotFoundException("Quiz not found");
            }

            var questions = await db.QuizQuestions.AsNoTracking().Where(x => x.QuizId == quizId).OrderBy(x => x.CreatedAt).ToListAsync(ct);
            return questions.Select(ToQuestionResponse).ToList();
        });
    }

    public async Task<QuizResponse> GetQuizByIdAsync(Guid quizId, CancellationToken ct)
    {
        var quiz = await db.Quizzes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == quizId, ct);
        if (quiz == null)
        {
            throw new NotFoundException("Quiz not found");
        }

        return new QuizResponse(quiz.Id, quiz.LessonId, quiz.Title);
    }

    private static LessonResponse ToLessonResponse(Lesson x) => new(
        x.Id,
        x.ModuleId,
        x.Title,
        x.Description,
        x.Content,
        x.OrderIndex,
        x.CreatedAt,
        x.UpdatedAt);

    private static ActivityResponse ToActivityResponse(LessonActivity x)
    {
        JsonElement? payload = null;
        if (!string.IsNullOrWhiteSpace(x.PayloadJson))
        {
            payload = JsonSerializer.Deserialize<JsonElement>(x.PayloadJson);
        }

        return new ActivityResponse(
            x.Id,
            x.LessonId,
            x.Type,
            x.Title,
            x.ImageUrl,
            payload,
            x.OrderIndex,
            x.CreatedAt,
            x.UpdatedAt);
    }

    private static QuizQuestionResponse ToQuestionResponse(QuizQuestion x) => new(
        x.Id,
        x.QuizId,
        x.Prompt,
        x.OptionA,
        x.OptionB,
        x.OptionC,
        x.OptionD,
        x.CorrectOption,
        x.CreatedAt,
        x.UpdatedAt);

    private static ActivityTypeResponse ToActivityTypeResponse(ActivityType x)
    {
        JsonElement? schema = null;
        if (!string.IsNullOrWhiteSpace(x.SchemaJson))
        {
            schema = JsonSerializer.Deserialize<JsonElement>(x.SchemaJson);
        }

        return new ActivityTypeResponse(
            x.Id,
            x.Key,
            x.DisplayName,
            x.Description,
            schema,
            x.CreatedAt,
            x.UpdatedAt);
    }
}
