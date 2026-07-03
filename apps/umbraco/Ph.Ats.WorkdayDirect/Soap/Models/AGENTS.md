# AGENTS.md

This folder contains the DTOs for the XML SOAP responses from Workday that are deserialized using the `System.Xml.Serialization` namespace. These models are generated from the XML responses received from Workday's SOAP API.

## Example XML

### Requistion Request

```XML
<?xml version='1.0' encoding='UTF-8'?>
<env:Envelope xmlns:env="http://schemas.xmlsoap.org/soap/envelope/">
	<env:Body>
		<bsvc:Get_Job_Requisitions_Request xmlns:bsvc="urn:com.workday/bsvc">
			<bsvc:Request_References bsvc:Skip_Non_Existing_Instances="false">
				<bsvc:Job_Requisition_Reference>
					<bsvc:ID bsvc:type="Job_Requisition_ID">R0018262</bsvc:ID>
				</bsvc:Job_Requisition_Reference>
			</bsvc:Request_References>
			<bsvc:Response_Group>
				<bsvc:Include_Reference>true</bsvc:Include_Reference>
				<bsvc:Include_Job_Requisition_Definition_Data>true</bsvc:Include_Job_Requisition_Definition_Data>
				<bsvc:Include_Job_Requisition_Restrictions_Data>true</bsvc:Include_Job_Requisition_Restrictions_Data>
				<bsvc:Include_Qualifications>true</bsvc:Include_Qualifications>
				<bsvc:Include_Job_Requisition_Attachments>true</bsvc:Include_Job_Requisition_Attachments>
				<bsvc:Include_Organizations>true</bsvc:Include_Organizations>
				<bsvc:Include_Roles>true</bsvc:Include_Roles>
			</bsvc:Response_Group>
		</bsvc:Get_Job_Requisitions_Request>
	</env:Body>
</env:Envelope>
```

Requistion Response
```xml
<?xml version='1.0' encoding='UTF-8'?>
<env:Envelope xmlns:env="http://schemas.xmlsoap.org/soap/envelope/">
    <env:Body>
        <wd:Get_Job_Requisitions_Response xmlns:wd="urn:com.workday/bsvc" wd:version="v45.0">
            <wd:Request_References>
                <wd:Job_Requisition_Reference>
                    <wd:ID wd:type="WID">19e3f54065e8100120160f02d6c70000</wd:ID>
                    <wd:ID wd:type="Job_Requisition_ID">R0018262</wd:ID>
                </wd:Job_Requisition_Reference>
            </wd:Request_References>
            <wd:Response_Group>
                <wd:Include_Reference>1</wd:Include_Reference>
                <wd:Include_Job_Requisition_Definition_Data>1</wd:Include_Job_Requisition_Definition_Data>
                <wd:Include_Job_Requisition_Restrictions_Data>1</wd:Include_Job_Requisition_Restrictions_Data>
                <wd:Include_Qualifications>1</wd:Include_Qualifications>
                <wd:Include_Job_Requisition_Attachments>1</wd:Include_Job_Requisition_Attachments>
                <wd:Include_Organizations>1</wd:Include_Organizations>
                <wd:Include_Roles>1</wd:Include_Roles>
            </wd:Response_Group>
            <wd:Response_Results>
                <wd:Total_Results>1</wd:Total_Results>
                <wd:Total_Pages>1</wd:Total_Pages>
                <wd:Page_Results>1</wd:Page_Results>
                <wd:Page>1</wd:Page>
            </wd:Response_Results>
            <wd:Response_Data>
                <wd:Job_Requisition>
                    <wd:Job_Requisition_Reference>
                        <wd:ID wd:type="WID">19e3f54065e8100120160f02d6c70000</wd:ID>
                        <wd:ID wd:type="Job_Requisition_ID">R0018262</wd:ID>
                    </wd:Job_Requisition_Reference>
                    <wd:Job_Requisition_Data>
                        <wd:Job_Requisition_Status_Reference>
                            <wd:ID wd:type="WID">a79256a1aece405c854ad3c143e912d7</wd:ID>
                            <wd:ID wd:type="Job_Requisition_Status_ID">OPEN</wd:ID>
                        </wd:Job_Requisition_Status_Reference>
                        <wd:Job_Requisition_Detail_Data>
                            <wd:Job_Posting_Title>Delivery Manager</wd:Job_Posting_Title>
                            <wd:Positions_Allocated>1</wd:Positions_Allocated>
                            <wd:Positions_Available>1</wd:Positions_Available>
                            <wd:Academic_Tenure_Eligible>0</wd:Academic_Tenure_Eligible>
                            <wd:Job_Description_Summary>93</wd:Job_Description_Summary>
                            <wd:Job_Description>&lt;p>&lt;span> Currently we are looking for a Delivery Manager – Release to join our Global Delivery team. Full description of the position and requirements can be found below.&lt;/span>&lt;/p>&lt;p>&lt;/p>&lt;p>&lt;span>Responsibilities:&lt;/span>&lt;/p>&lt;ul>&lt;li>Plan, coordinate, and be responsible for deployment releases spanning various settings for multiple engineering teams.&lt;/li>&lt;li>&lt;span>Define release schedules in collaboration with Scrum Masters, QA, R&amp;amp;D, and DevOps, ensuring alignment with business priorities.&lt;/span>&lt;/li>&lt;li>&lt;span>Communicate release plans and status updates to partners, including commercial teams, NOC, and Tech Ops.&lt;/span>&lt;/li>&lt;li>&lt;span>Ensure compliance with change management and governance processes.&lt;/span>&lt;/li>&lt;li>Own and lead the delivery roadmap for systems engineering and operations groups.&lt;/li>&lt;li>Assist in planning incoming requests and projects to the systems engineering and operations team, streamlining delivery processes wherever possible.&lt;/li>&lt;li>&lt;span>Lead kickoff and status meetings to communicate objectives, deliverables, and expectations to development and operations teams.&lt;/span>&lt;/li>&lt;li>&lt;span>Develop weekly and monthly reports that provide a comprehensive overview of ongoing and upcoming releases and projects for the Infrastructure and DevOps teams.&lt;/span>&lt;/li>&lt;li>&lt;span>See opportunities to improve release predictability, efficiency, and quality.&lt;/span>&lt;/li>&lt;li>&lt;span>Contribute to continuous improvement initiatives, including ways of working, standards, and principles. &lt;/span>&lt;/li>&lt;/ul>&lt;p>&lt;/p&gt;&lt;p>&lt;span>Requirements:&lt;/span>&lt;/p>&lt;ul>&lt;li>High proficiency in English, excellent oral and written communication in English is required&lt;/li>&lt;li>&lt;span>2&amp;#43; years of experience in software delivery management, release management, or related roles.&lt;/span>&lt;/li>&lt;li>Consistent record of leading sophisticated release cycles across multiple environments and teams.&lt;/li>&lt;li>Experience in DevOps practices, CI/CD pipelines, and infrastructure projects.&lt;/li>&lt;li>Strong understanding of software development lifecycle (SDLC) and Agile methodologies.&lt;/li>&lt;li>&lt;span>Experience with JIRA and Confluence is a must. Experience with Monday or Smartsheet is advantage.&lt;/span>&lt;/li>&lt;li>&lt;span>Understanding of ITIL processes and change management principles.&lt;/span>&lt;/li>&lt;li>&lt;span>Proactive, detail-attentive individual; self-motivated, results orienteteammateyer.&lt;/span>&lt;/li>&lt;li>&lt;span>Outstanding interpersonal skills, open-minded, out-of-the-box thinker.&lt;/span>&lt;/li>&lt;li>&lt;span>Ability to communicate equally well with clients, managers, team leaders, developers.&lt;/span>&lt;/li>&lt;li>&lt;span>Ability to empower and drive colleagues towards success.&lt;/span>&lt;/li>&lt;li>&lt;span>Able to comprehend any business-related information from various sources (such as BI, media, etc.)&lt;/span>&lt;/li>&lt;li>Experience working in global teams and leading releases across different regions.&lt;/li>&lt;li>Flexibility to work during critical release windows and handle issues.&lt;/li>&lt;/ul>&lt;p>&lt;/p>&lt;p>&lt;/p></wd:Job_Description>
                            <wd:Additional_Job_Description>&lt;div>&lt;p>&lt;/p>&lt;ul>&lt;li>&lt;/li>&lt;/ul>&lt;/div></wd:Additional_Job_Description>
                            <wd:Available_for_Recruiting>1</wd:Available_for_Recruiting>
                            <wd:Replacement_for_Worker_Reference>
                                <wd:ID wd:type="WID">822f6232012f1001a6e328ba355a0000</wd:ID>
                                <wd:ID wd:type="Employee_ID">115179</wd:ID>
                            </wd:Replacement_for_Worker_Reference>
                            <wd:Confidential_Job_Requisition>0</wd:Confidential_Job_Requisition>
                            <wd:Job_Application_Template_Reference>
                                <wd:ID wd:type="WID">c9255ff673cb01d07ced9888624a9400</wd:ID>
                                <wd:ID wd:type="Job_Application_Template_Reference_ID">JOB_APPLICATION_TEMPLATE-6-1</wd:ID>
                            </wd:Job_Application_Template_Reference>
                        </wd:Job_Requisition_Detail_Data>
                        <wd:Hiring_Requirement_Data>
                            <wd:Recruiting_Start_Date>2025-12-18</wd:Recruiting_Start_Date>
                            <wd:Target_Hire_Date>2026-01-27</wd:Target_Hire_Date>
                            <wd:Job_Profile_Reference>
                                <wd:ID wd:type="WID">5870f6ab58e61001e7bf9ae626b80000</wd:ID>
                                <wd:ID wd:type="Job_Profile_ID">2150211</wd:ID>
                            </wd:Job_Profile_Reference>
                            <wd:Worker_Type_Reference>
                                <wd:ID wd:type="WID">d588c41a446c11de98360015c5e6daf6</wd:ID>
                                <wd:ID wd:type="Worker_Type_ID">EE</wd:ID>
                            </wd:Worker_Type_Reference>
                            <wd:Position_Worker_Type_Reference>
                                <wd:ID wd:type="WID">514bb18f9ff5011b0bc54590a34e0507</wd:ID>
                                <wd:ID wd:type="Employee_Type_ID">Regular</wd:ID>
                            </wd:Position_Worker_Type_Reference>
                            <wd:Remote_Type_Reference>
                                <wd:ID wd:type="WID">f725ad8f53351001151a0b6cbab60000</wd:ID>
                                <wd:ID wd:type="Job_Requisition_Remote_Type_ID">Hybrid</wd:ID>
                            </wd:Remote_Type_Reference>
                            <wd:Primary_Location_Reference>
                                <wd:ID wd:type="WID">b1ffd607659310017e5f0637254f0000</wd:ID>
                                <wd:ID wd:type="Location_ID">SOFBGR</wd:ID>
                            </wd:Primary_Location_Reference>
                            <wd:Primary_Job_Posting_Location_Reference>
                                <wd:ID wd:type="WID">b1ffd607659310017e5f0637254f0000</wd:ID>
                                <wd:ID wd:type="Location_ID">SOFBGR</wd:ID>
                            </wd:Primary_Job_Posting_Location_Reference>
                            <wd:Time_Type_Reference>
                                <wd:ID wd:type="WID">ebefa304a018018c6976661b624a4900</wd:ID>
                                <wd:ID wd:type="Position_Time_Type_ID">Full_time</wd:ID>
                            </wd:Time_Type_Reference>
                            <wd:Scheduled_Weekly_Hours>40</wd:Scheduled_Weekly_Hours>
                            <wd:Spotlight_Job>0</wd:Spotlight_Job>
                        </wd:Hiring_Requirement_Data>
                        <wd:Position_Data>
                            <wd:Position_Reference>
                                <wd:ID wd:type="WID">822f6232012f10019f71adb661d60000</wd:ID>
                                <wd:ID wd:type="Position_ID">P10016997</wd:ID>
                            </wd:Position_Reference>
                        </wd:Position_Data>
                        <wd:Questionnaire_Reference>
                            <wd:Questionnaire_for_Internal_Career_Site_Reference>
                                <wd:ID wd:type="WID">5ccc0ece058d1001636fba8010f40000</wd:ID>
                                <wd:ID wd:type="Questionnaire_ID">QUESTIONNAIRE-3-459</wd:ID>
                            </wd:Questionnaire_for_Internal_Career_Site_Reference>
                            <wd:Questionnaire_for_External_Career_Site_Reference>
                                <wd:ID wd:type="WID">d9041db9e0141000b69c0f9df43d0000</wd:ID>
                                <wd:ID wd:type="Questionnaire_ID">QUESTIONNAIRE-3-444</wd:ID>
                            </wd:Questionnaire_for_External_Career_Site_Reference>
                        </wd:Questionnaire_Reference>
                        <wd:Supervisory_Organization_Reference>
                            <wd:ID wd:type="WID">822f6232012f100141d2a055bd250000</wd:ID>
                            <wd:ID wd:type="Organization_Reference_ID">SUP-ORG-2475</wd:ID>
                        </wd:Supervisory_Organization_Reference>
                        <wd:Organization_Data>
                            <wd:Organization_Assignments_Data>
                                <wd:Company_Assignment_Reference>
                                    <wd:ID wd:type="WID">b1ffd607659310018259a4c7a03a0000</wd:ID>
                                    <wd:ID wd:type="Organization_Reference_ID">PPBGR</wd:ID>
                                    <wd:ID wd:type="Company_Reference_ID">PPBGR</wd:ID>
                                </wd:Company_Assignment_Reference>
                                <wd:Cost_Center_Assignment_Reference>
                                    <wd:ID wd:type="WID">0d584b90d9111000be08db9f02220000</wd:ID>
                                    <wd:ID wd:type="Organization_Reference_ID">L075D818</wd:ID>
                                    <wd:ID wd:type="Cost_Center_Reference_ID">L075D818</wd:ID>
                                </wd:Cost_Center_Assignment_Reference>
                                <wd:Business_Unit_Assignment_Reference>
                                    <wd:ID wd:type="WID">e9129b5b409a10018a9155a7b7cd0000</wd:ID>
                                    <wd:ID wd:type="Business_Unit_ID">Content and Aggregation</wd:ID>
                                </wd:Business_Unit_Assignment_Reference>
                            </wd:Organization_Assignments_Data>
                        </wd:Organization_Data>
                        <wd:Role_Assignment_Data>
                            <wd:Role_Assignment_Reference>
                                <wd:ID wd:type="WID">6e2f38d628cf1000b2d88989cec40000</wd:ID>
                            </wd:Role_Assignment_Reference>
                            <wd:Effective_Date>2025-03-31</wd:Effective_Date>
                            <wd:Role_Reference>
                                <wd:ID wd:type="WID">514bb18f9ff5017b671815acaa4e7a1f</wd:ID>
                                <wd:ID wd:type="Organization_Role_ID">Primary_Recruiter</wd:ID>
                            </wd:Role_Reference>
                            <wd:Role_Assignee>
                                <wd:Role_Assignee_Reference>
                                    <wd:ID wd:type="WID">822f6232012f10019f6bf05c46680000</wd:ID>
                                    <wd:ID wd:type="Position_ID">P10016926</wd:ID>
                                </wd:Role_Assignee_Reference>
                                <wd:Worker_Reference>
                                    <wd:ID wd:type="WID">6e5376cec0611001a6a1c13e8d020000</wd:ID>
                                    <wd:ID wd:type="Employee_ID">115106</wd:ID>
                                </wd:Worker_Reference>
                            </wd:Role_Assignee>
                        </wd:Role_Assignment_Data>
                        <wd:Requisition_Compensation_Data>
                            <wd:Primary_Compensation_Basis>34243.77</wd:Primary_Compensation_Basis>
                            <wd:Compensatable_Guidelines_Data>
                                <wd:Compensation_Package_Reference>
                                    <wd:ID wd:type="WID">3fc5c10fcd8d01bdadbd28421f54f9f4</wd:ID>
                                    <wd:ID wd:type="Compensation_Package_ID">GENERAL_COMPENSATION_PACKAGE</wd:ID>
                                </wd:Compensation_Package_Reference>
                                <wd:Compensation_Grade_Reference>
                                    <wd:ID wd:type="WID">5870f6ab58e61001e5bb894f879f0000</wd:ID>
                                    <wd:ID wd:type="Compensation_Grade_ID">PMO.PROJ.IC4</wd:ID>
                                </wd:Compensation_Grade_Reference>
                                <wd:Compensation_Grade_Profile_Reference>
                                    <wd:ID wd:type="WID">3fd32fa617fe1001cb2af0cba28d0001</wd:ID>
                                    <wd:ID wd:type="Compensation_Grade_Profile_ID">PMO - Project Management - 300 - IC4 : BGR</wd:ID>
                                </wd:Compensation_Grade_Profile_Reference>
                            </wd:Compensatable_Guidelines_Data>
                            <wd:Pay_Plan_Data>
                                <wd:Pay_Plan_Sub_Data>
                                    <wd:Pay_Plan_Reference>
                                        <wd:ID wd:type="WID">3fc5c10fcd8d016e86b27f24c653b702</wd:ID>
                                        <wd:ID wd:type="Compensation_Plan_ID">Salary_Plan</wd:ID>
                                    </wd:Pay_Plan_Reference>
                                    <wd:Amount>34243.77</wd:Amount>
                                    <wd:Currency_Reference>
                                        <wd:ID wd:type="WID">eae312fc5152410cb4c8b452c26320a6</wd:ID>
                                        <wd:ID wd:type="Currency_ID">EUR</wd:ID>
                                        <wd:ID wd:type="Currency_Numeric_Code">978</wd:ID>
                                    </wd:Currency_Reference>
                                    <wd:Frequency_Reference>
                                        <wd:ID wd:type="WID">ebefa304a01801e2f08e661b624a4a00</wd:ID>
                                        <wd:ID wd:type="Frequency_ID">Annual</wd:ID>
                                    </wd:Frequency_Reference>
                                </wd:Pay_Plan_Sub_Data>
                            </wd:Pay_Plan_Data>
                        </wd:Requisition_Compensation_Data>
                    </wd:Job_Requisition_Data>
                </wd:Job_Requisition>
            </wd:Response_Data>
        </wd:Get_Job_Requisitions_Response>
    </env:Body>
</env:Envelope>
```
---

### Job Posting Request

```xml
<?xml version='1.0' encoding='UTF-8'?>
<env:Envelope xmlns:env="http://schemas.xmlsoap.org/soap/envelope/">
    <env:Body>
        <bsvc:Get_Job_Postings_Request xmlns:bsvc="urn:com.workday/bsvc">
            <bsvc:Request_Criteria>
				<bsvc:Job_Requisition_Reference>
					<bsvc:ID bsvc:type="Job_Requisition_ID">R0018262</bsvc:ID>
				</bsvc:Job_Requisition_Reference>
                <bsvc:Show_Only_Active_Job_Postings>true</bsvc:Show_Only_Active_Job_Postings>
                <bsvc:Show_Only_External_Job_Postings>true</bsvc:Show_Only_External_Job_Postings>
                <bsvc:Exclude_Future_Job_Postings>false</bsvc:Exclude_Future_Job_Postings>
            </bsvc:Request_Criteria>
            <bsvc:Response_Filter>
                <bsvc:Page>1</bsvc:Page>
                <bsvc:Count>999</bsvc:Count>
            </bsvc:Response_Filter>
            <bsvc:Response_Group>
                <bsvc:Include_Reference>false</bsvc:Include_Reference>
                <bsvc:Include_Job_Requisition_Restrictions_Data>false</bsvc:Include_Job_Requisition_Restrictions_Data>
                <bsvc:Include_Job_Requisition_Definition_Data>false</bsvc:Include_Job_Requisition_Definition_Data>
                <bsvc:Include_Qualifications>false</bsvc:Include_Qualifications>
                <bsvc:Include_Job_Requisition_Attachments>false</bsvc:Include_Job_Requisition_Attachments>
            </bsvc:Response_Group>
        </bsvc:Get_Job_Postings_Request>
    </env:Body>
</env:Envelope>
```

### Job Posting Response

```xml
<?xml version='1.0' encoding='UTF-8'?>
<env:Envelope xmlns:env="http://schemas.xmlsoap.org/soap/envelope/">
    <env:Body>
        <wd:Get_Job_Postings_Response xmlns:wd="urn:com.workday/bsvc" wd:version="v45.0">
            <wd:Request_Criteria>
                <wd:Job_Requisition_Reference>
                    <wd:ID wd:type="WID">19e3f54065e8100120160f02d6c70000</wd:ID>
                    <wd:ID wd:type="Job_Requisition_ID">R0018262</wd:ID>
                </wd:Job_Requisition_Reference>
                <wd:Show_Only_Active_Job_Postings>1</wd:Show_Only_Active_Job_Postings>
                <wd:Show_Only_External_Job_Postings>1</wd:Show_Only_External_Job_Postings>
                <wd:Exclude_Future_Job_Postings>0</wd:Exclude_Future_Job_Postings>
            </wd:Request_Criteria>
            <wd:Response_Filter>
                <wd:Page>1</wd:Page>
                <wd:Count>999</wd:Count>
            </wd:Response_Filter>
            <wd:Response_Group>
                <wd:Include_Reference>0</wd:Include_Reference>
                <wd:Include_Job_Requisition_Restrictions_Data>0</wd:Include_Job_Requisition_Restrictions_Data>
                <wd:Include_Job_Requisition_Definition_Data>0</wd:Include_Job_Requisition_Definition_Data>
                <wd:Include_Qualifications>0</wd:Include_Qualifications>
                <wd:Include_Job_Requisition_Attachments>0</wd:Include_Job_Requisition_Attachments>
            </wd:Response_Group>
            <wd:Response_Results>
                <wd:Total_Results>1</wd:Total_Results>
                <wd:Total_Pages>1</wd:Total_Pages>
                <wd:Page_Results>1</wd:Page_Results>
                <wd:Page>1</wd:Page>
            </wd:Response_Results>
            <wd:Response_Data>
                <wd:Job_Posting>
                    <wd:Job_Posting_Data>
                        <wd:Job_Posting_ID>JOB_POSTING-3-46648</wd:Job_Posting_ID>
                        <wd:Job_Posting_Title>Delivery Manager</wd:Job_Posting_Title>
                        <wd:Job_Posting_Description>&lt;p>&lt;span> Currently we are looking for a Delivery Manager – Release to join our Global Delivery team. Full description of the position and requirements can be found below.&lt;/span>&lt;/p>&lt;p>&lt;/p>&lt;p>&lt;span>Responsibilities:&lt;/span>&lt;/p>&lt;ul>&lt;li>Plan, coordinate, and be responsible for deployment releases spanning various settings for multiple engineering teams.&lt;/li>&lt;li>&lt;span>Define release schedules in collaboration with Scrum Masters, QA, R&amp;amp;D, and DevOps, ensuring alignment with business priorities.&lt;/span>&lt;/li>&lt;li>&lt;span>Communicate release plans and status updates to partners, including commercial teams, NOC, and Tech Ops.&lt;/span>&lt;/li>&lt;li>&lt;span>Ensure compliance with change management and governance processes.&lt;/span>&lt;/li>&lt;li>Own and lead the delivery roadmap for systems engineering and operations groups.&lt;/li>&lt;li>Assist in planning incoming requests and projects to the systems engineering and operations team, streamlining delivery processes wherever possible.&lt;/li>&lt;li>&lt;span>Lead kickoff and status meetings to communicate objectives, deliverables, and expectations to development and operations teams.&lt;/span>&lt;/li>&lt;li>&lt;span>Develop weekly and monthly reports that provide a comprehensive overview of ongoing and upcoming releases and projects for the Infrastructure and DevOps teams.&lt;/span>&lt;/li>&lt;li>&lt;span>See opportunities to improve release predictability, efficiency, and quality.&lt;/span>&lt;/li>&lt;li>&lt;span>Contribute to continuous improvement initiatives, including ways of working, standards, and principles. &lt;/span>&lt;/li>&lt;/ul>&lt;p>&lt;/p&gt;&lt;p>&lt;span>Requirements:&lt;/span>&lt;/p>&lt;ul>&lt;li>High proficiency in English, excellent oral and written communication in English is required&lt;/li>&lt;li>&lt;span>2&amp;#43; years of experience in software delivery management, release management, or related roles.&lt;/span>&lt;/li>&lt;li>Consistent record of leading sophisticated release cycles across multiple environments and teams.&lt;/li>&lt;li>Experience in DevOps practices, CI/CD pipelines, and infrastructure projects.&lt;/li>&lt;li>Strong understanding of software development lifecycle (SDLC) and Agile methodologies.&lt;/li>&lt;li>&lt;span>Experience with JIRA and Confluence is a must. Experience with Monday or Smartsheet is advantage.&lt;/span>&lt;/li>&lt;li>&lt;span>Understanding of ITIL processes and change management principles.&lt;/span>&lt;/li>&lt;li>&lt;span>Proactive, detail-attentive individual; self-motivated, results orienteteammateyer.&lt;/span>&lt;/li>&lt;li>&lt;span>Outstanding interpersonal skills, open-minded, out-of-the-box thinker.&lt;/span>&lt;/li>&lt;li>&lt;span>Ability to communicate equally well with clients, managers, team leaders, developers.&lt;/span>&lt;/li>&lt;li>&lt;span>Ability to empower and drive colleagues towards success.&lt;/span>&lt;/li>&lt;li>&lt;span>Able to comprehend any business-related information from various sources (such as BI, media, etc.)&lt;/span>&lt;/li>&lt;li>Experience working in global teams and leading releases across different regions.&lt;/li>&lt;li>Flexibility to work during critical release windows and handle issues.&lt;/li>&lt;/ul>&lt;p>&lt;/p>&lt;p>&lt;/p>&lt;p style="text-align:inherit">&lt;/p>&lt;p style="text-align:left">&lt;b>Travel Expectations&lt;/b>&lt;/p>None&lt;p style="text-align:inherit">&lt;/p>&lt;p style="text-align:left">&lt;b>Additional Information&lt;/b>&lt;/p>&lt;p style="text-align:left">This role is subject to mandatory background screening and regulatory approvals. As part of your employment with Aristocrat, you may be required to complete a criminal background check, submit fingerprints, and obtain licenses or registrations with applicable gaming regulatory authorities.&lt;/p>&lt;p style="text-align:inherit">&lt;/p>&lt;p style="text-align:left">Aristocrat operates in a highly regulated environment and holds licenses in over 340 gaming jurisdictions worldwide. To meet our global compliance obligations, you will be required to provide the disclosure of relevant personal and background information to government agencies, sovereign nations/tribal regulators, and other applicable gaming regulatory bodies. This is a condition of Aristocrat’s gaming licenses. The specific information required may vary depending on the jurisdiction and project assignment.&lt;/p>&lt;p style="text-align:inherit">&lt;/p>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;div>&lt;p style="text-align:left">&lt;i>&lt;span>At this time, we are unable to sponsor work visas for this position. Candidates must be authorized to work in the job posting location for this position on a full-time basis without the need for current or future visa sponsorship.&lt;/span> &lt;/i>&lt;/p>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div>&lt;/div></wd:Job_Posting_Description>
                        <wd:Job_Posting_Site_Reference>
                            <wd:ID wd:type="WID">6201e019dfd60113482b6fe3ac57f61a</wd:ID>
                            <wd:ID wd:type="Job_Posting_Site_ID">AristocratExternalCareersSite</wd:ID>
                        </wd:Job_Posting_Site_Reference>
                        <wd:External_Job_Path>https://aristocrat3.wd3.myworkdayjobs-impl.com/AristocratExternalCareersSite/job/Bulgaria---Sofia/Delivery-Manager_R0018262</wd:External_Job_Path>
                        <wd:External_Apply_URL>https://aristocrat3.wd3.myworkdayjobs-impl.com/AristocratExternalCareersSite/job/Bulgaria---Sofia/Delivery-Manager_R0018262/apply</wd:External_Apply_URL>
                        <wd:Job_Requisition_Reference>
                            <wd:ID wd:type="WID">19e3f54065e8100120160f02d6c70000</wd:ID>
                            <wd:ID wd:type="Job_Requisition_ID">R0018262</wd:ID>
                        </wd:Job_Requisition_Reference>
                        <wd:Job_Requisition_ID>R0018262</wd:Job_Requisition_ID>
                        <wd:Job_Posting_Remote_Type_Data>
                            <wd:Remote_Type_Reference>
                                <wd:ID wd:type="WID">f725ad8f53351001151a0b6cbab60000</wd:ID>
                                <wd:ID wd:type="Job_Requisition_Remote_Type_ID">Hybrid</wd:ID>
                            </wd:Remote_Type_Reference>
                            <wd:External_Name>Hybrid</wd:External_Name>
                        </wd:Job_Posting_Remote_Type_Data>
                        <wd:Job_Posting_Location_Data>
                            <wd:Primary_Location_Reference>
                                <wd:ID wd:type="WID">b1ffd607659310017e5f0637254f0000</wd:ID>
                                <wd:ID wd:type="Location_ID">SOFBGR</wd:ID>
                            </wd:Primary_Location_Reference>
                        </wd:Job_Posting_Location_Data>
                        <wd:Job_Posting_Start_Date>2026-02-11</wd:Job_Posting_Start_Date>
                        <wd:Primary_Posting>0</wd:Primary_Posting>
                        <wd:Forecasted_Payout>0</wd:Forecasted_Payout>
                        <wd:Job_Family_Reference>
                            <wd:ID wd:type="WID">5870f6ab58e61001e28a1e50984a0000</wd:ID>
                            <wd:ID wd:type="Job_Family_ID">Project Management_JF</wd:ID>
                        </wd:Job_Family_Reference>
                        <wd:Job_Family_Group_Reference>
                            <wd:ID wd:type="WID">5870f6ab58e61001e2a52e28913c0000</wd:ID>
                            <wd:ID wd:type="Job_Family_ID">PMO_JFG</wd:ID>
                        </wd:Job_Family_Group_Reference>
                        <wd:Time_Type_Reference>
                            <wd:ID wd:type="WID">ebefa304a018018c6976661b624a4900</wd:ID>
                            <wd:ID wd:type="Position_Time_Type_ID">Full_time</wd:ID>
                        </wd:Time_Type_Reference>
                        <wd:Job_Type_Reference>
                            <wd:ID wd:type="WID">514bb18f9ff5011b0bc54590a34e0507</wd:ID>
                            <wd:ID wd:type="Employee_Type_ID">Regular</wd:ID>
                        </wd:Job_Type_Reference>
                        <wd:Supervisory_Organization_Reference>
                            <wd:ID wd:type="WID">822f6232012f100141d2a055bd250000</wd:ID>
                            <wd:ID wd:type="Organization_Reference_ID">SUP-ORG-2475</wd:ID>
                        </wd:Supervisory_Organization_Reference>
                        <wd:Similar_Jobs_Reference>
                            <wd:ID wd:type="WID">af475f78b36410011be9d51eb1f90002</wd:ID>
                            <wd:ID wd:type="Job_Posting_ID">JOB_POSTING-3-46645</wd:ID>
                        </wd:Similar_Jobs_Reference>
                    </wd:Job_Posting_Data>
                </wd:Job_Posting>
            </wd:Response_Data>
        </wd:Get_Job_Postings_Response>
    </env:Body>
</env:Envelope>
```


