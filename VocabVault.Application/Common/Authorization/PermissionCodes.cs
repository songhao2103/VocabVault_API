namespace VocabVault.Application.Common.Authorization;

public static class PermissionCodes
{
    public static class User
    {
        public const string View = "User.View";
        public const string Create = "User.Create";
        public const string Update = "User.Update";
        public const string Delete = "User.Delete";
        public const string Lock = "User.Lock";
    }

    public static class Vocabulary
    {
        public const string View = "Vocabulary.View";
        public const string Create = "Vocabulary.Create";
        public const string Update = "Vocabulary.Update";
        public const string Delete = "Vocabulary.Delete";
        public const string Import = "Vocabulary.Import";
    }

    public static class Role
    {
        public const string View = "Role.View";
        public const string Manage = "Role.Manage";
    }

    public static class Permission
    {
        public const string View = "Permission.View";
    }

    /// <summary>Xem / gán / gỡ role và permission trực tiếp của người dùng.</summary>
    public static class UserAccess
    {
        public const string View = "UserAccess.View";
        public const string Manage = "UserAccess.Manage";
    }

    public static class AiAssistant
    {
        public const string Use = "AiAssistant.Use";
    }

    /// <summary>Làm bài tập ôn từ. Các dạng bài dùng AI cần thêm AiAssistant.Use.</summary>
    public static class Exercise
    {
        public const string Use = "Exercise.Use";
    }
}
