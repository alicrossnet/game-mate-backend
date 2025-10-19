namespace GameMateAPI.Shared.Constants;

public static class EmailConstants
{
	public static class Subjects
	{
		public const string ForgetPassword = "Account Password Reset Request";
	}

	public static class TemplatePath
	{
		// all the static file get copied to main project build folder
		private static readonly string basePath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates");

		// all template path
		public static string ForgetPassword = $"{basePath}/ForgetPasswordEmail.html";
	}
}
