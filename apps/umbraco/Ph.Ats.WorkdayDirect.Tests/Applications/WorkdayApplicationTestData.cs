using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.WorkdayDirect.Tests.Applications;

internal static class WorkdayApplicationTestData
{
    public static ApplicationSubmitRequest CreateQuestionnaireSubmissionWithRawOrder()
    {
        return new ApplicationSubmitRequest
        {
            FormId = "workday-R0019205",
            JobId = "r0019205",
            Values =
            [
                new ApplicationSubmissionValueDto
                {
                    FieldId = "firstName",
                    Name = "firstName",
                    Value = "Test"
                },
                new ApplicationSubmissionValueDto
                {
                    FieldId = "lastName",
                    Name = "lastName",
                    Value = "Candidate"
                },
                new ApplicationSubmissionValueDto
                {
                    FieldId = "emailAddress",
                    Name = "emailAddress",
                    Value = "candidate@workday-test.invalid"
                },
                new ApplicationSubmissionValueDto
                {
                    FieldId = "question-d9041db9e0141000b69c1037b17b0000",
                    Name = "question-d9041db9e0141000b69c1037b17b0000",
                    Value = "QUESTION_MULTIPLE_CHOICE_ANSWER-3-1470",
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = "d9041db9e0141000b69c1037b17b0000",
                        QuestionSetKey = "d9041db9e0141000b69c0f9df43d0000",
                        QuestionType = "MULTIPLE_CHOICE_SINGLE_SELECT",
                        QuestionOrder = "a",
                        DisplayOrder = 0
                    }
                }
            ],
            Files = [],
            Meta = new Dictionary<string, string?>()
        };
    }
}
