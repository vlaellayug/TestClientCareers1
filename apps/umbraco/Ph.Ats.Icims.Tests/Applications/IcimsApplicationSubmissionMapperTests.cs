using System.Text.Json;
using FluentAssertions;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.Icims.Tests.Applications
{
    /// <summary>
    /// Tests for <c>IcimsApplicationSubmissionMapper</c>. These guard the wire-format invariants
    /// the iCIMS API enforces — every fix from the initial bring-up bug-hunt is regression-tested
    /// here so we catch the same shape mistakes via unit tests rather than via 400s from iCIMS.
    /// </summary>
    [TestClass]
    public sealed class IcimsApplicationSubmissionMapperTests
    {
        // -------- Identity / strongly-typed person properties -------------------

        [TestMethod]
        public void Map_PopulatesIdentityFieldsOnPersonPayload()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Person.FirstName.Should().Be("Jane");
            result.Person.LastName.Should().Be("Doe");
            result.Person.Email.Should().Be("jane.doe@example.com");
            result.Person.Phones.Should().ContainSingle()
                .Which.PhoneNumber.Should().Be("+447700900123");
        }

        [TestMethod]
        public void Map_PhoneTypeDefaultsToMobile()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Person.Phones!.Single().PhoneType.Value.Should().Be("Mobile");
        }

        [TestMethod]
        public void Map_ExistingCandidateLookupEmailMatchesPersonEmail()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.ExistingCandidateLookupEmail.Should().Be("jane.doe@example.com");
        }

        [TestMethod]
        public void Map_MissingIdentityField_ThrowsInvalidRequest()
        {
            var request = IcimsTestData.BuildRequest();
            request = request with { Values = request.Values.Where(v => v.FieldId != "email").ToList() };

            var act = () => IcimsTestData.BuildMapper().Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        // -------- Folder / roles wire format (regression: HTTP 400, errorCode 33) --------

        [TestMethod]
        public void Map_FolderIsWrittenWithIdOnly_NoValue()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Person.Folder.Should().NotBeNull();
            result.Person.Folder!.Id.Should().Be("D32007");
            result.Person.Folder.Value.Should().BeNull(
                "iCIMS rejects writes that include the read-only 'value' member on folder references");
        }

        [TestMethod]
        public void Map_PersonPayload_HasNoRolesProperty()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            var json = JsonSerializer.Serialize(result.Person);
            json.Should().NotContain("\"roles\":",
                "'roles' is not in DiDi's live person schema and iCIMS rejects POST /people when it's present");
        }

        // -------- JsonExtensionData flattening (regression: malformed JSON 400) ------

        [TestMethod]
        public void Map_ExtraFieldsFlattenAsTopLevelKeys()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "workAuth", IcimsField = "field29518", Stage = "person", ControlType = "select", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "workAuth", Name = "workAuth", Value = "Yes" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            // The exact assertion that would have caught the JsonObject bug: field29518 must be a
            // top-level sibling of firstname, not nested inside an anonymous object.
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field29518", out var field29518).Should().BeTrue(
                "extra fields must serialise as top-level keys, not as a nested object");
            field29518.GetString().Should().Be("Yes");
        }

        [TestMethod]
        public void Map_FullPayloadIsValidJsonOneObjectDeep()
        {
            // Exercises the full request shape we shipped to DiDi sandbox. Any malformation
            // (the bug we hit) would surface as a JsonException on the parse below.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddFields(new[]
                {
                    new IcimsExtraFieldDefinition { FieldId = "workAuth", IcimsField = "field29518", Stage = "person", Wrap = "raw" },
                    new IcimsExtraFieldDefinition { FieldId = "gender", IcimsField = "gender", Stage = "person", Wrap = "raw" }
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "workAuth", Name = "workAuth", Value = "Yes" },
                new ApplicationSubmissionValueDto { FieldId = "gender", Name = "gender", Value = "Female" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            // ReadAllProperties parses successfully and exposes every key as a sibling.
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.ValueKind.Should().Be(JsonValueKind.Object);

            var keys = doc.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet();
            keys.Should().Contain(new[] { "firstname", "lastname", "email", "phones", "folder", "field29518", "gender" });
        }

        // -------- Wrap mode matrix -----------------------------------------------

        [TestMethod]
        public void Map_RawWrap_EmitsString()
        {
            var json = SerializePersonWithField("field29518", "raw", "Yes");

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field29518").GetString().Should().Be("Yes");
        }

        [TestMethod]
        public void Map_ListNodeWrap_EmitsObjectWithIdProperty()
        {
            var json = SerializePersonWithField("field28220", "listNode", "C28335");

            using var doc = JsonDocument.Parse(json);
            var node = doc.RootElement.GetProperty("field28220");
            node.ValueKind.Should().Be(JsonValueKind.Object);
            node.GetProperty("id").GetString().Should().Be("C28335");
        }

        [TestMethod]
        public void Map_BooleanWrap_EmitsBoolean()
        {
            var json = SerializePersonWithField("field30001", "boolean", "Yes");

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field30001").GetBoolean().Should().BeTrue();
        }

        [TestMethod]
        public void Map_NumberWrap_EmitsNumber()
        {
            var json = SerializePersonWithField("field30002", "number", "42");

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field30002").GetDecimal().Should().Be(42m);
        }

        [TestMethod]
        public void Map_LinkWrap_EmitsStringUrl()
        {
            var json = SerializePersonWithField("socialaccounturl", "link", "https://www.linkedin.com/in/jane");

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("socialaccounturl").GetString().Should().Be("https://www.linkedin.com/in/jane");
        }

        [TestMethod]
        public void Map_ConstantWrap_AlwaysEmitsEvenWithoutSubmittedValue()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "alwaysTrue",
                    IcimsField = "field30100",
                    Stage = "person",
                    Wrap = "constant",
                    ConstantValue = "Yes"
                });
            });

            var result = IcimsTestData.BuildMapper(config).Map(IcimsTestData.BuildRequest());
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field30100").GetString().Should().Be("Yes");
        }

        [TestMethod]
        public void Map_EmptyOptionalScalar_IsOmittedFromPayload()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "optionalNote",
                    IcimsField = "field30999",
                    Stage = "person",
                    Wrap = "raw"
                });
            });

            // No "optionalNote" value submitted — the field should not appear in the payload at all.
            var result = IcimsTestData.BuildMapper(config).Map(IcimsTestData.BuildRequest());
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field30999", out _).Should().BeFalse();
        }

        // -------- Reserved-field guard -------------------------------------------

        [TestMethod]
        public void Map_ExtraFieldTargetingReservedProperty_RoutesToStrongTypedSlot()
        {
            // firstname is a reserved iCIMS property. The mapper must route it onto Person.FirstName
            // (not into AdditionalProperties), to avoid duplicate keys in the output JSON.
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("firstname").GetString().Should().Be("Jane");

            // No duplicate keys — JsonDocument would throw on a duplicate; explicit count guards future change.
            doc.RootElement.EnumerateObject().Count(p => p.Name == "firstname").Should().Be(1);
        }

        // -------- Conditional sections (defensive submission-side enforcement) ---

        [TestMethod]
        public void Map_ConditionalField_OutsideActiveSection_IsDropped()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "usSponsorship", IcimsField = "field29489", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "usSponsorship",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                    },
                    fieldIds: new[] { "usSponsorship" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "usSponsorship", Name = "usSponsorship", Value = "Yes" }
            });

            // primaryCountryCode is not "US" — the conditional section is inactive, so the tampered
            // usSponsorship value must be silently dropped.
            var jobAttributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["primaryCountryCode"] = "GB"
            };

            var result = IcimsTestData.BuildMapper(config).Map(request, jobAttributes);
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field29489", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_ConditionalField_InsideActiveSection_IsKept()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "usSponsorship", IcimsField = "field29489", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "usSponsorship",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                    },
                    fieldIds: new[] { "usSponsorship" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "usSponsorship", Name = "usSponsorship", Value = "Yes" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(
                request,
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["primaryCountryCode"] = "US"
                });

            var json = JsonSerializer.Serialize(result.Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field29489").GetString().Should().Be("Yes");
        }

        // -------- Workflow payload -----------------------------------------------

        [TestMethod]
        public void Map_PopulatesWorkflowFromConfig()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest("9994"));

            result.Workflow.BaseProfile.Should().Be(9994L);
            result.Workflow.Status.Id.Should().Be("C2010");
            result.Workflow.SourceChannel.Should().Be("Applied");
            result.Workflow.Source.Should().Be("DiDi Career Website");
            result.Workflow.SourceName.Should().Be("DiDi Career Website");
            result.Workflow.AssociatedProfile.Should().Be(0L, "candidate id is filled in by the adapter post-create");
        }

        [TestMethod]
        public void Map_NonNumericJobId_ThrowsInvalidRequest()
        {
            var request = IcimsTestData.BuildRequest("not-a-number");

            var act = () => IcimsTestData.BuildMapper().Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        // -------- CV file validation ---------------------------------------------

        [TestMethod]
        public void Map_MissingCvFile_ThrowsInvalidRequest()
        {
            var request = IcimsTestData.BuildRequest() with { Files = Array.Empty<ApplicationSubmissionFileDto>() };

            var act = () => IcimsTestData.BuildMapper().Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        [TestMethod]
        public void Map_ClassicDocCv_IsRejected()
        {
            // Per Happydance policy + the FormBuilder file settings, only .pdf and .docx are accepted.
            var request = IcimsTestData.BuildRequest(cvFileName: "candidate.doc", cvContentType: "application/msword");

            var act = () => IcimsTestData.BuildMapper().Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        [TestMethod]
        public void Map_NonBase64Cv_ThrowsInvalidRequest()
        {
            var request = IcimsTestData.BuildRequest(cvBase64: "not%%%base64");

            var act = () => IcimsTestData.BuildMapper().Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        [TestMethod]
        public void Map_OversizedCv_ThrowsInvalidRequest()
        {
            var config = IcimsTestData.BuildConfig(c => c.ResumeMaxBytes = 4); // ridiculous cap to force rejection
            var request = IcimsTestData.BuildRequest(); // sample CV is bigger than 4 bytes

            var act = () => IcimsTestData.BuildMapper(config).Map(request);

            act.Should().Throw<ApplicationSubmissionException>()
                .Which.Code.Should().Be(ApplicationSubmissionErrorCode.InvalidRequest);
        }

        [TestMethod]
        public void Map_ValidCv_IsCaptured()
        {
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Resume.Should().NotBeNull();
            result.Resume!.FileName.Should().Be("candidate.pdf");
            result.Resume.ContentType.Should().Be("application/pdf");
            result.Resume.Bytes.Should().NotBeEmpty();
        }

        // -------- Wrap mode edge cases ------------------------------------------

        [TestMethod]
        public void Map_NumberWrap_NonNumericValue_IsDropped()
        {
            // Garbage in the number slot must not 400 the request — the mapper drops the field.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "yearsExperience", IcimsField = "field30050", Stage = "person", Wrap = "number"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "yearsExperience", Name = "yearsExperience", Value = "lots" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field30050", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_BooleanWrap_FalsyInputs_EmitFalse()
        {
            foreach (var falsy in new[] { "No", "false", "0", "anything-else" })
            {
                var json = SerializePersonWithField("field30001", "boolean", falsy);
                using var doc = JsonDocument.Parse(json);
                doc.RootElement.GetProperty("field30001").GetBoolean()
                    .Should().BeFalse("'{0}' is not in the truthy set {{true, yes, 1}}", falsy);
            }
        }

        [TestMethod]
        public void Map_UnknownWrap_FallsBackToRawString()
        {
            // A typo in config should not 400 — the mapper logs and emits the value raw.
            var json = SerializePersonWithField("field30200", "lstNode", "C28335");

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field30200").GetString().Should().Be("C28335");
        }

        [TestMethod]
        public void Map_WhitespaceOnlyScalar_IsTreatedAsEmptyAndOmitted()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "optionalNote", IcimsField = "field30999", Stage = "person", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "optionalNote", Name = "optionalNote", Value = "   " }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field30999", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_JsonElementScalar_IsUnwrappedToString()
        {
            // The FE may serialise values as JsonElement (string / bool / number) rather than CLR primitives.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "workAuth", IcimsField = "field29518", Stage = "person", Wrap = "raw"
                });
            });

            using var stringElement = JsonDocument.Parse("\"Yes\"");
            using var numberElement = JsonDocument.Parse("42");
            using var boolElement = JsonDocument.Parse("true");

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "workAuth", Name = "workAuth", Value = stringElement.RootElement.Clone() }
            });

            var json = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(request).Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field29518").GetString().Should().Be("Yes");
        }

        [TestMethod]
        public void Map_DuplicateScalarValues_LastWriteWins()
        {
            // Two submissions for the same field id — the mapper keeps the last (matches GroupBy + Last semantics).
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "workAuth", IcimsField = "field29518", Stage = "person", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "workAuth", Name = "workAuth", Value = "Yes" },
                new ApplicationSubmissionValueDto { FieldId = "workAuth", Name = "workAuth", Value = "No" }
            });

            var json = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(request).Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field29518").GetString().Should().Be("No");
        }

        // -------- Reserved-field guard (extended) --------------------------------

        [TestMethod]
        public void Map_ReservedFolderExtra_IsDropped_DoesNotOverwriteFolder()
        {
            // An extra targeting the reserved `folder` slot must not clobber the strongly-typed Folder
            // set from config — it should be skipped with a warning.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "folderOverride", IcimsField = "folder", Stage = "person", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "folderOverride", Name = "folderOverride", Value = "D99999" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);

            result.Person.Folder!.Id.Should().Be("D32007", "config-driven folder must survive an extra-field collision");

            var json = JsonSerializer.Serialize(result.Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.EnumerateObject().Count(p => p.Name == "folder").Should().Be(1);
        }

        [TestMethod]
        public void Map_MiddleName_RoutesToTypedSlot()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "middleName", IcimsField = "middlename", Stage = "person", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "middleName", Name = "middleName", Value = "Quinn" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);

            result.Person.MiddleName.Should().Be("Quinn");

            var json = JsonSerializer.Serialize(result.Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.EnumerateObject().Count(p => p.Name == "middlename").Should().Be(1);
        }

        [TestMethod]
        public void Map_PhonesReservedField_BuildsSingleMobileEntry()
        {
            // The default config already maps `phone -> phones` with Wrap=phone; this nails down
            // the resulting payload shape (primary=true, mobile listnode value, single entry).
            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Person.Phones.Should().ContainSingle();
            var phone = result.Person.Phones!.Single();
            phone.PhoneNumber.Should().Be("+447700900123");
            phone.PhoneType.Value.Should().Be("Mobile");
            phone.Primary.Should().BeTrue();
        }

        // -------- Stage routing --------------------------------------------------

        [TestMethod]
        public void Map_WorkflowStageExtra_DoesNotLandOnPersonPayload()
        {
            // A `Stage="workflow"` field must be filtered out of the person payload entirely —
            // the workflow payload currently carries only config-driven fields, not extras.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "workflowNote", IcimsField = "field40000", Stage = "workflow", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "workflowNote", Name = "workflowNote", Value = "internal" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field40000", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_BothStageExtra_LandsOnPersonPayload()
        {
            // `Stage="both"` must be treated as person-eligible (per IsPersonStage).
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "sharedFlag", IcimsField = "field41000", Stage = "both", Wrap = "raw"
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "sharedFlag", Name = "sharedFlag", Value = "Yes" }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            var json = JsonSerializer.Serialize(result.Person);

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field41000").GetString().Should().Be("Yes");
        }

        // -------- Conditional sections (extended) -------------------------------

        [TestMethod]
        public void Map_ConditionalSection_MultiplePredicates_AllMustMatch()
        {
            // Predicates AND together — one failing predicate drops the whole section.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "usVeteran", IcimsField = "field29490", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "usVeteran",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" },
                        new IcimsJobMetadataPredicate { Attribute = "hireType", Operator = "equals", Value = "FullTime" }
                    },
                    fieldIds: new[] { "usVeteran" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "usVeteran", Name = "usVeteran", Value = "Yes" }
            });

            // First predicate matches, second doesn't — section inactive, field dropped.
            var jobAttributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["primaryCountryCode"] = "US",
                ["hireType"] = "Contract"
            };

            var json = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(request, jobAttributes).Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field29490", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_ConditionalSection_NullJobAttributes_TreatsSectionAsInactive()
        {
            // When the caller can't supply job attributes, a predicate-gated section must default to inactive.
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "usSponsorship", IcimsField = "field29489", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "usSponsorship",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "primaryCountryCode", Operator = "equals", Value = "US" }
                    },
                    fieldIds: new[] { "usSponsorship" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "usSponsorship", Name = "usSponsorship", Value = "Yes" }
            });

            // jobAttributes omitted — mapper passes an empty dictionary to the evaluator.
            var json = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(request).Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("field29489", out _).Should().BeFalse();
        }

        [TestMethod]
        public void Map_ConditionalSection_InOperator_KeepsValueWhenAttributeInList()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "regionFlag", IcimsField = "field42000", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "regionFlag",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "primaryCountryCode", Operator = "in", Values = new List<string> { "US", "CA", "MX" } }
                    },
                    fieldIds: new[] { "regionFlag" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "regionFlag", Name = "regionFlag", Value = "Yes" }
            });

            var jobAttributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["primaryCountryCode"] = "CA"
            };

            var json = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(request, jobAttributes).Person);
            using var doc = JsonDocument.Parse(json);
            doc.RootElement.GetProperty("field42000").GetString().Should().Be("Yes");
        }

        [TestMethod]
        public void Map_ConditionalSection_HasValueOperator_RequiresNonEmptyAttribute()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "remotePerk", IcimsField = "field43000", Stage = "person", Wrap = "raw"
                });
                c.ExtraFields.AddConditionalSection(
                    sectionId: "remotePerk",
                    match: new[]
                    {
                        new IcimsJobMetadataPredicate { Attribute = "remoteFlag", Operator = "hasValue" }
                    },
                    fieldIds: new[] { "remotePerk" });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "remotePerk", Name = "remotePerk", Value = "Yes" }
            });

            // Empty value — hasValue fails, section inactive.
            var emptyJson = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(
                request,
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["remoteFlag"] = "  " }).Person);
            using (var doc = JsonDocument.Parse(emptyJson))
            {
                doc.RootElement.TryGetProperty("field43000", out _).Should().BeFalse();
            }

            // Any non-empty value — hasValue passes, section active.
            var setJson = JsonSerializer.Serialize(IcimsTestData.BuildMapper(config).Map(
                request,
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["remoteFlag"] = "Hybrid" }).Person);
            using (var doc = JsonDocument.Parse(setJson))
            {
                doc.RootElement.GetProperty("field43000").GetString().Should().Be("Yes");
            }
        }

        // -------- Workflow / CV extensions --------------------------------------

        [TestMethod]
        public void Map_WorkflowStatusId_IsConfigDriven()
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.WorkflowStatusId = "C9999";
                c.SourceChannel = "Custom";
                c.Source = "Custom Source";
                c.SourceName = "Custom Source Name";
            });

            var result = IcimsTestData.BuildMapper(config).Map(IcimsTestData.BuildRequest());

            result.Workflow.Status.Id.Should().Be("C9999");
            result.Workflow.SourceChannel.Should().Be("Custom");
            result.Workflow.Source.Should().Be("Custom Source");
            result.Workflow.SourceName.Should().Be("Custom Source Name");
        }

        [TestMethod]
        public void Map_ResumeBytes_RoundtripsBase64()
        {
            // The CV's base64 must decode to the exact bytes the FE sent — no padding, no re-encoding.
            var expected = System.Text.Encoding.UTF8.GetBytes("%PDF-1.4\n");

            var result = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest());

            result.Resume!.Bytes.Should().Equal(expected);
        }

        [TestMethod]
        public void Map_CvExactlyAtResumeMaxBytes_IsAccepted()
        {
            // Boundary: a CV exactly at the configured cap must pass — only strictly over should reject.
            var expectedBytes = Convert.FromBase64String(IcimsTestData.SampleCvBase64);
            var config = IcimsTestData.BuildConfig(c => c.ResumeMaxBytes = expectedBytes.Length);

            var result = IcimsTestData.BuildMapper(config).Map(IcimsTestData.BuildRequest());

            result.Resume!.Bytes.Should().HaveCount(expectedBytes.Length);
        }

        [TestMethod]
        public void Map_CvFileNameCaseInsensitiveExtension_IsAccepted()
        {
            // The extension check is case-insensitive — `.PDF` and `.DocX` must be accepted.
            var pdfResult = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest(cvFileName: "Resume.PDF"));
            pdfResult.Resume!.FileName.Should().Be("Resume.PDF");

            var docxResult = IcimsTestData.BuildMapper().Map(IcimsTestData.BuildRequest(
                cvFileName: "Resume.DocX",
                cvContentType: "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
            docxResult.Resume!.FileName.Should().Be("Resume.DocX");
        }

        // -------- Helpers --------------------------------------------------------

        /// <summary>
        /// Convenience: configures a single extra field with the requested wrap mode, submits the
        /// matching value, and returns the serialised <see cref="IcimsPersonPayload"/> so callers
        /// can assert on the wire shape directly.
        /// </summary>
        private static string SerializePersonWithField(string icimsField, string wrap, string value)
        {
            var config = IcimsTestData.BuildConfig(c =>
            {
                c.ExtraFields.AddField(new IcimsExtraFieldDefinition
                {
                    FieldId = "extra",
                    IcimsField = icimsField,
                    Stage = "person",
                    Wrap = wrap
                });
            });

            var request = IcimsTestData.BuildRequest(extraValues: new[]
            {
                new ApplicationSubmissionValueDto { FieldId = "extra", Name = "extra", Value = value }
            });

            var result = IcimsTestData.BuildMapper(config).Map(request);
            return JsonSerializer.Serialize(result.Person);
        }
    }
}
