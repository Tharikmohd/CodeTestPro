namespace CodeTestPro.Api.DTOs;

public record AdminLoginRequest(string Email, string Password);
public record AdminRegisterRequest(string Name, string Email, string Password);
public record StudentSendOtpRequest(string Email);
public record StudentVerifyOtpRequest(string Email, string Otp);

public record StudentProfileRequest(
    string Name,
    string Dept,
    string College,
    string Year,
    string Batch
);

public record CreateMcqRequest(
    int TopicId,
    string QuestionText,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string CorrectOption,
    int Marks
);

public record ImportGoogleSheetRequest(int TopicId, string SheetUrl);

public record TestCaseDto(string Input, string ExpectedOutput, bool IsSample);

public record CreateCodingQuestionRequest(
    int TopicId,
    string Title,
    string Description,
    string StarterCode,
    int Marks,
    List<TestCaseDto> TestCases
);

public record RunCodeRequest(
    string Language,
    string Code,
    string Input
);

public record RunSampleTestsRequest(
    int CodingQuestionId,
    string Code
);

public record McqAnswerSubmission(int QuestionId, string SelectedOption);
public record CodingAnswerSubmission(int QuestionId, string Code);

public record SubmitAssessmentRequest(
    int TopicId,
    List<McqAnswerSubmission> McqAnswers,
    List<CodingAnswerSubmission> CodingAnswers
);

public record CreateTopicRequest(
    string Name,
    string LanguageKey,
    string Description,
    int DurationMinutes,
    bool IsPublished
);

public record UpdateSmtpRequest(
    string Host,
    int Port,
    string Username,
    string Password,
    string FromEmail,
    bool EnableSsl
);

public record TestSmtpRequest(string ToEmail);

public record UpdateMcqRequest(
    string QuestionText,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string CorrectOption,
    int Marks
);

public record UpdateCodingQuestionRequest(
    string Title,
    string Description,
    string StarterCode,
    int Marks
);
