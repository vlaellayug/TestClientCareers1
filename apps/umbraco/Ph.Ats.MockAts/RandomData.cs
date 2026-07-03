using System.Globalization;
using System.Text;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Extensions;

namespace Ph.Ats.MockAts
{

    /// <summary>
    /// Used to generate random data
    /// </summary>
    internal static class RandomData
    {
        internal static readonly TextInfo textInfo = new CultureInfo("en-GB", false).TextInfo;

        internal static readonly DateTime BaseDate = DateTime.Parse("2022-09-01");


        internal static readonly string[] MarketingSkills = ["Strong written and verbal communication skills", "The ability to analyze data, understand market trends", "Develop innovative campaigns, solve problems, and engage audiences in unique ways", "The ability to produce and edit high-quality content"];
        internal static readonly string[] ClientServiceSkills = ["You will need great communication skills", "An ability to multitask and work with multiple clients", "Proven customer service skills", "A passion for helping people and resolving issues effectively", "Experience working in a customer-facing environment", "Strong listening and empathy skills"];
        internal static readonly string[] SalesSkills = ["Proven track record in sales", "Ability to communicate complex ideas in a simple way", "An understanding of market dynamics", "Ability to think on your feet"];
        internal static readonly string[] PmSkills = ["Time organisation skills", "Experience with project management software", "Timelines / GANT charts", "Excellent communication skills", "Ability to multitask"];


        public static readonly List<Team> Teams =
        [
            new Team("Software Engineering")
            {
                Keywords = ["IT", "Information Technology", "Software", "ITC", "Technical Solutions", "Sitemap", "JavaScript", "SCALA", "H123"],
                SubTeams = ["Frontend", "Backend", "DevOps", "Mobile", "Full Stack", "QA"],
                Titles =
                [
                    new("Web Developer", ["Javascript", "HTML", "CSS"]),
                    new("iOS Applications Programmer", ["iOS", "Apple", "Swift", "Mobile", "App"]),
                    new("Java Developer", ["Java", "Applets", "OOP", "Software"]),
                    new("PHP / Wordpress Dev", ["Wordpress", "CMS", "PHP", "Laravel"]),
                    new("AI Machine Learning Engineer", ["Artificial Intelligence", "Machine Learning", "A.I.", "OpenAI"]),
                    new("JavaScript / Node Developer", ["Node", "JavaScript"]),
                    new("Python Engineer", ["Python developer"]),
                    new("Computer Systems Analyst"),
                    new("QA Engineer", ["Quality Assurance", "Software", "QA", "quality"]),
                    new("Computer Programmer (Embedded Systems)"),
                    new("Database Administrator", ["DBA", "SQL", "Oracle", "MySQL"]),
                    new("Software Developer"),
                    new("C++ Engineer", ["OOP", "5+ years programming experience"]),
                    new("HTML / CSS Frontend Webdev", ["CSS", "HTML", "JavaScript"]),
                    new("Android Developer", ["Android Studio", "Java", "XML"]),
                    new("Game Developer (Unity)", ["3D", "DirectX", "OpenGL", "Unity"]),
                    new("React / VueJS Developer", ["Frontend", "WebDev"]),
                    new("PHP Web Developer", ["PHP", "Web Development", "LAMP", "JavaScript"]),
                    new("Umbraco CMS Developer", ["CMS Experience", "Content Management", "Umbraco", "content population"]),
                    new("Programmer Analyst"),
                    new("SQL / T-SQL Specialist", ["SQL", "database", "T-SQL", "Oracle"]),
                    new("VB.NET Software Engineer"),
                    new("Blockchain Developer", ["Digital Ledger", "blockchain", "digital ledger technology"]),
                    new("Scala Programmer"),
                    new("Front-end Web Developer", ["HTML", "CSS", "JavaScript", "React", "Node.js", "front-end scripting", "git"]),
                    new("Backend Software Engineer"),
                    new("Oracle DBA", ["SQL Framework", "Oracle", "SQL"]),
                    new("JavaScript / TypeScript / Node Developer", ["HTML", "CSS", "JavaScript", "React", "Node.js", "front-end scripting"]),
                    new("ML Engineer", ["Python", "Machine Learning", "OpenAI API"]),
                    new("Django / Python Web Developer", ["MVC Framework"]),
                    new("Ruby / Rails Developer", ["Ruby on Rails"]),
                    new("Systems Analyst (Mainframe)"),
                    new("Scala Developer", ["Scala", "Backend"]),
                    new("Front-end Engineer", ["JavaScript", "HTML", "CSS", "3+ years experience"]),
                    new("Backend Applications Developer", ["C++", "Object Orientated Programming"]),
                    new("Unix / Linux Administrator"),
                    new("Kotlin Software Developer"),
                    new("C/C++ Software Developer"),
                    new("Mobile Game Developer (iOS / Android)", ["iOS", "Android", "Mobile", "Java", "Swift", "C"]),
                    new("Rust Systems Programmer"),
                    new("MVC ASP.NET Web Developer", ["model view framework", "Microsoft .NET", "ASP.NET", "NET 6.0"]),
                    new("Java Spring Developer", ["Java", "Spring Boot", "Microservices"]),
                    new("Software Architect / Solutions", ["Architecture", "Design", "Composition"]),
                    new("Node.js Backend Developer", ["Node.js", "Express", "REST API"]),
                    new("React / VueJs Web Engineer"),
                    new("Windows Application Developer (C++, C#)", ["C# or any c language", "RUST (preferable)"]),
                    new("Unity 3D Programmer"),
                    new("Applications Developer (Linux)"),
                    new("Backend Web Developer", ["server side programming", "development", "modern language"]),
                    new("Graphic Web Designer", ["CGI", "Workstation", "AutoCAD"]),
                    new("Networking Wizard", ["web application firewall"]),
                    new("Webmaster / Content Manager"),
                    new("Rust Web Developer"),
                    new("Go Developer"),
                    new("R Developer (Embedded Systems)"),
                    new("Microprocessor Architect"),
                    new("Games Programmer (3D / DirectX)", ["Direct X", "OpenGL", "OOP", "3D Studio"]),
                    new("C# ASP.NET Developer", ["Microsoft ASP.NET Core", "HTML/CSS", "TypeScript"]),
                    new("Ruby on Rails Web Specialist"),
                    new("Business Analysts (Software)", ["Gathering requirements"]),
                    new("Software Analyst", ["Requirements gathering", "Analyitical Framework"]),
                    new("Computer Programmer (Python)", ["Python", "ML", "AI"]),
                    new("Frontend Web Developer", ["HTML", "CSS", "JavaScript"]),
                    new("React Developer", ["Javascript / Node.JS"]),
                    new("WebDev Opportunity"),
                    new("Java Beans / Apache Developer", ["Java", "OOP", "Linux", "Apache Webserver"]),
                    new("AI & Machine Learning Programmer", ["OpenAI API", "ML", "Python", "Scala"]),
                    new("App Developer", ["iOS", "Android", "SWIFT"]),
                    new("Mobile Game Developer", ["iOS or Android", "game development", "mobile operating system", "SWIFT", "JAVA"]),
                    new("JavaScript / HTML WebDev", ["HTML", "CSS", "JavaScript"]),
                    new("Go / Scala Developer"),
                    new("C++ Programmer", ["OOP", "Program Design", "System Architecture"]),
                    new("Platform Engineer", ["Kubernetes", "Docker", "CI/CD", "Infrastructure as Code"]),
                    new("Site Reliability Engineer", ["SRE", "monitoring", "incident response", "automation"]),
                    new("Software Engineer C#", ["C#", "Microsoft .NET", ".NET Core or Framework", "MSDN"]),
                    new("DevOps Engineer", ["Microsoft Azure", "Amazon Web Services"]),
                    new("Cloud Engineer", ["AWS", "Azure", "Google Cloud"]),
                    new("AWS Cloud Architect"),
                    new("Microsoft Azure Specialist", ["Microsoft Azure", "Amazon Web Services"]),
                    new("Test Automation Engineer (TDD)", ["test automation", "testing", "test framework"]),
                    new("Perl Programmer"),
                    new("Full-stack Javascript Developer", ["Node.js", "backend and frontend", "HTML / CSS"]),
                    new("Web Applications Architect"),
                    new("Backend Developer (Java)", ["object orientated programming", "software architecture"]),
                    new("Software Developer and Tester", ["testing", "software testing", "quality assurance"])
                ]
            },
            new Team("Marketing")
            {
                Keywords = ["Marketing", "Inbound", "Advertising", "Sales", "Promotion", "Social Media", "Selling", "inbound", "client facing", "liasing", "telephone communication"],
                SubTeams = ["Digital Marketing", "Content", "SEO", "Brand", "Social Media"],
                Titles =
                [
                    new("Marketing Executive", ["Inbound Sales", "inbound calls", "client services"]),
                    new("Marketing Manager", MarketingSkills),
                    new("Retail Marketing Exec", MarketingSkills),
                    new("Executive Marketing Assistant", ["Inbound Sales", "inbound calls", "client services"]),
                    new("Marketing Exec", ["Inbound Sales", "inbound calls", "client services"]),
                    new("Digital Marketing Officer", MarketingSkills),
                    new("Content Marketing Specialist", ["Sales Communication"]),
                    new("Communications Manager"),
                    new("Marketing Assistant", ["Inbound Sales", "inbound calls", "client services"]),
                    new("Marketing & Communications Exec"),
                    new("Product Manager"),
                    new("Social Media Specialist", ["Facebook", "Twitter", "LinkedIn "]),
                    new("Copywriter", ["Excellent written skills"]),
                    new("Brand Manager"),
                    new("Marketing Officer", ["strategry and selling", "Hubspot"]),
                    new("Digital Communications Executive"),
                    new("Marketing Assistant", MarketingSkills),
                    new("Communications Officer"),
                    new("Brand Communications Director"),
                    new("Sales Manager", ["Inbound Sales", "inbound calls", "client services"]),
                    new("Sales Executive", SalesSkills),
                    new("Sales & Brand Manager (Technology)", ["Salesforce" , "Hubspot", "Technology Team"]),
                    new("Telesales Operative"),
                    new("Retail Sales Executive", SalesSkills),
                    new("New Business Advisor"),
                    new("Executive Marketing Manager"),
                    new("Customer Advisor Representative"),
                    new("Outbound Marketing Officer", ["Google"]),
                    new("Inbound / Social Marketing Exec"),
                    new("Copywriter and Content Marketer"),
                    new("Inbound Sales Manager", ["Salesforce" , "Hubspot"]),
                    new("Marketing Exec"),
                    new("Telesales Executive", SalesSkills),
                    new("Inbound Marketing Specialist", MarketingSkills),
                    new("Salesforce Specialist", ["Salesforce", "CRM", "client services"]),
                    new("Sales Specialist", SalesSkills),
                    new("Inbound Sales Operator"),
                    new("Marketing Sales Exec", SalesSkills),
                    new("Sales Rep", SalesSkills),
                    new("Retail Sales Operator", SalesSkills),
                    new("Outbound Sales and Marketing", SalesSkills),
                    new("Regional Sales Manager", SalesSkills),
                    new("Retail Sales Advisor", SalesSkills)
                ]
            },
            new Team("Client Support")
            {
                Keywords = ["Client", "Services", "People", "Customers", "Relationship Manager", "Customer Relations", "Client Services", "Customer", "Management"],
                SubTeams = ["Customer Service", "Technical Support", "Account Management"],
                Titles =
                [
                    new("Client Services Executive", ["Client Communication"]),
                    new("Project Manager (Technology)", PmSkills),
                    new("Account Manager", PmSkills),
                    new("Account Exectutive"),
                    new("Client Satisfaction Manager"),
                    new("Client Director"),
                    new("Account Assistant"),
                    new("Project Manager / AM", PmSkills),
                    new("Project Scheduler", PmSkills),
                    new("Project Administrator", ["People Management", "Budget", "client services"]),
                    new("Customer Support Assistant", ClientServiceSkills),
                    new("Customer Support Manager", ClientServiceSkills),
                    new("Customer Care Executive", ClientServiceSkills),
                    new("Guest Services Admin"),
                    new("Business Relationship Developer"),
                    new("Head of Business Relations"),
                    new("Partner Support Exec"),
                    new("Call Center Support"),
                    new("Help Desk Operator", ["Help Desk Operations"]),
                    new("Support Officer"),
                    new("Client Services Officer", PmSkills),
                    new("Client Management", ClientServiceSkills),
                    new("Telephone Support Operator"),
                    new("Client & Project Manager", PmSkills),
                    new("Custom Relations Officer"),
                    new("Business Advisor"),
                    new("Human Resource Manager"),
                    new("HR Manager"),
                    new("Customer Success Manager", ClientServiceSkills),
                    new("Head of Customer Success", ClientServiceSkills),
                    new("Customer Call Agent", ClientServiceSkills),
                    new("Client Services Operative"),
                    new("Customer Care Assistant", ClientServiceSkills),
                    new("Project Management Consultant"),
                    new("Customer Relations Officer"),
                    new("Success Manager (Client Services)", ClientServiceSkills),
                    new("Customer Relations Manager", ClientServiceSkills),
                    new("Client Support Officer", ClientServiceSkills),
                    new("Project Support Officer"),
                    new("Project Management Lead", PmSkills),
                    new("Operational Support Manager"),
                    new("Customer Support Liaison Agent", ClientServiceSkills),
                    new("Customer Operations and Support", ClientServiceSkills),
                    new("HR and People Officer"),
                    new("Client and Customer Advisor", ClientServiceSkills),
                    new("Client Support Staff", ClientServiceSkills),
                    new("Client Advocate", ClientServiceSkills),
                    new("Customer and Client Support", ClientServiceSkills),
                    new("Agile Delivery Manager")
                ]
            },
            new Team("Financial Services")
            {
                Keywords = ["Finance", "Money", "Financial", "Accounting", "Bookkeeping", "Credit", "Advice", "Finance", "credit"],
                SubTeams = ["Accounting", "Payroll", "Audit", "Tax", "Risk"],
                Titles =
                [
                    new("Finance Officer", ["Money Management", "Financial Credit"]),
                    new("Accountant"),
                    new("Stock Taker"),
                    new("Chief Financial Officer"),
                    new("Head of Finance"),
                    new("Payroll Support Officer", ["Staff Pay", "Payment Advice"]),
                    new("Actuary"),
                    new("Financial Actuary"),
                    new("Head Bookkeeper"),
                    new("Financial Risk Officer"),
                    new("Accountant / Bookeeper"),
                    new("Money and Finance Admin"),
                    new("Treasurer"),
                    new("Finance Manager"),
                    new("Financial Advisor"),
                    new("Chief Financial Officer"),
                    new("Financial Analyst"),
                    new("Payroll Clerk"),
                    new("Bookkeeping Assistant"),
                    new("Financial Renumeration Officer"),
                    new("Purchasing Manager"),
                    new("Economist / Forecaster"),
                    new("Financial Forecast Advisor"),
                    new("Finance Analyst"),
                    new("Purchasing Clerk"),
                    new("Personal Finance Advisor"),
                    new("CFO"),
                    new("Budget Clerk"),
                    new("Payroll Engineer"),
                    new("Account Management Exec"),
                    new("Finance and Payroll Officer"),
                    new("Financial Risk Advisor"),
                    new("Financial Manager"),
                    new("Financial Risk Manager"),
                    new("Accountant / Bookkeeper"),
                    new("Retail Accountant"),
                    new("Accounts Manager"),
                    new("Financial Affairs Officer"),
                    new("Filing Clerk"),
                    new("Head of Energy")
                ]
            },
            new Team("IT HelpDesk")
            {
                Keywords = ["Helpdesk", "Support", "Computer", "IT", "ITC", "Network", "Server", "Linux/Unix", "Windows OS", "Firewall", "WAF", "maintenance", "operating system", "networking", "server maintenance"],
                SubTeams = ["Infrastructure", "Network", "Security", "Cloud"],
                Titles =
                [
                    new("ITC Officer"),
                    new("Help Desk Assistant"),
                    new("IT Support Officer"),
                    new("Information Tech Officer"),
                    new("Help Desk Operator"),
                    new("Help Desk Support Officer"),
                    new("IT Security Analyst", ["cybersecurity", "vulnerability assessment", "SIEM"]),
                    new("IT Help Desk Admin"),
                    new("IT Support Admin"),
                    new("Support Manager"),
                    new("IT Systems Engineer"),
                    new("Infrastructure Analyst"),
                    new("ITC Support Officer"),
                    new("Help Assistant"),
                    new("HelpDesk Support"),
                    new("IT Network Assistant"),
                    new("Information Technology Support"),
                    new("Firewall Management Officer"),
                    new("Networking Engineer"),
                    new("Support Staff"),
                    new("ITC Support"),
                    new("LINUX Network Admin"),
                    new("DevOps Operative"),
                    new("Cloud Platforms Support"),
                    new("Online Systems Analyst"),
                    new("Network Support"),
                    new("Windows Server Administrator"),
                    new("Network Administrator"),
                    new("Network Architect"),
                    new("Tester"),
                    new("TDD / Scrum Master"),
                    new("Agile Delivery Executive"),
                    new("Patch Management Analyst"),
                    new("Agile Support Director"),
                    new("Director of IT Services"),
                    new("Agile / Scrum Manager"),
                    new("Endpoint Security Engineer", ["endpoint protection", "antivirus", "MDM"]),
                    new("IT Procurement Specialist"),
                    new("Service Desk Analyst"),
                    new("IT Asset Manager"),
                    new("Help Desk and Support Advisor")
                ]
            },
            new Team("Executive Management")
            {
                Keywords = ["Executive", "Solicitor", "Legal", "Law", "Legal Documents"],
                SubTeams = ["Leadership", "Human Resources", "Legal", "Retail", "Backend"],
                Titles =
                [
                    new("Legal Officer", ["Legal Society", "Law"]),
                    new("Legal Assistant"),
                    new("ITC Lawyer"),
                    new("Solicitor"),
                    new("Conveyancing Solicitor"),
                    new("Legal Advisor"),
                    new("Lawyer"),
                    new("Legal Representative"),
                    new("Legal Support Officer"),
                    new("Legal Advice Officer"),
                    new("Legal Support Staff"),
                    new("Lawyer / Solicitor"),
                    new("Legal Clerk"),
                    new("HR Legal Support"),
                    new("Financial Legal Support Officer"),
                    new("Legal Manager"),
                    new("Law Advisor"),
                    new("Solicitor (Corporate)"),
                    new("Intellectual Property Officer"),
                    new("Regulatory Compliance Exec"),
                    new("Litigation Officer"),
                    new("Privacy Clerk"),
                    new("GDPR Advisor"),
                    new("Legal Conflict Management Advisor"),
                    new("Head of Global Litigation"),
                    new("Inhouse Counsel"),
                    new("Deputy General Counsel"),
                    new("Legal Partner"),
                    new("VP Legal & Compliance"),
                    new("Legal Services Director"),
                    new("Contract Analyst"),
                    new("Legal Associate"),
                    new("Legal Strategist"),
                    new("Legal Secretary"),
                    new("Mortgage Adviser"),
                    new("Biotech Security Advisor"),
                    new("Credit Manager"),
                    new("Credit Advisor"),
                    new("Charity Fundraiser"),
                    new("Financial Services Consultant"),
                    new("Telephone Finance Advisor"),
                    new("Legal Services Rep"),
                    new("Legal & Finance Advisor"),
                    new("Legislation Officer"),
                    new("Legal Solicitor"),
                    new("Financial Lawyer"),
                    new("Corporate Law Officer"),
                    new("Criminal Lawyer"),
                    new("Public Defender")
                ]
            },
            new Team("Operations")
            {
                Keywords = ["Property", "General Duties", "managing people", "a large team", "brownfield and greenfield projects", "building"],
                SubTeams = ["Facilities", "Clinical", "Logistics", "Supply Chain"],
                Titles =
                [
                    new("Building Officer", ["Construction", "Building Manager"]),
                    new("Construction Assistant"),
                    new("Building Manager"),
                    new("Facilities Coordinator"),
                    new("Builder"),
                    new("Construction Engineer"),
                    new("Conveyor"),
                    new("HGV Driver"),
                    new("Retail Store Assistant"),
                    new("Delivery Driver"),
                    new("Cleaner"),
                    new("Laundry Operator"),
                    new("Dental Nurse"),
                    new("Medical Researcher"),
                    new("Clinical Nurse"),
                    new("Teaching Assistant"),
                    new("Early Years Practitioner"),
                    new("Quantity Surveyor"),
                    new("Warehouse Operative"),
                    new("Plumber"),
                    new("Heavy Goods Vehicle Driver"),
                    new("Front of House"),
                    new("Waiting Staff"),
                    new("Delivery Driver"),
                    new("Store Manager"),
                    new("Stocktaking Assistant"),
                    new("Logistics Coordinator"),
                    new("Beautician"),
                    new("Hair Stylist / Beautician"),
                    new("Courier / Electric Biker"),
                    new("Store Assistant"),
                    new("Retail Assistant"),
                    new("Social Worker"),
                    new("Cleaner / Housekeeper"),
                    new("Store Assistant"),
                    new("Retail Sales Exec"),
                    new("Design Manager"),
                    new("Conveyancing Manager"),
                    new("Truck Driver / Haulier"),
                    new("Waiting Staff"),
                    new("Chemical Engineer"),
                    new("Biotech Exec"),
                    new("Laboratory Assistant"),
                    new("Domestic Cleaner")
                ]
            },
            new Team("Design")
            {
                Keywords = ["graphic design", "CAD", "Photoshop", "Adobe suite", "Figma", "Illustrator", "InDesign", "computer design", "drawing", "typography", "visual identity"],
                SubTeams = ["Graphic Design", "UX/UI", "Motion", "Branding"],
                Titles =
                [
                    new("Graphic Designer", ["Photoshop", "Illustrator", "Figma"]),
                    new("Senior Graphic Designer", ["Photoshop", "Illustrator", "Figma", "brand guidelines"]),
                    new("Designer (Graphic)", ["Photoshop", "Figma", "InDesign"]),
                    new("Digital Designer", ["Photoshop", "Figma", "HTML/CSS", "digital media"]),
                    new("Web Designer", ["Photoshop", "Figma", "HTML", "CSS"]),
                    new("Website Designer", ["Figma", "Photoshop", "UX principles", "responsive design"]),
                    new("UX Designer", ["user experience", "wireframing", "prototyping", "Figma"]),
                    new("UI Designer", ["user interface", "design systems", "Figma", "component libraries"]),
                    new("UX/UI Designer", ["Figma", "user research", "prototyping", "usability testing"]),
                    new("Product Designer", ["Figma", "user research", "design systems", "cross-functional collaboration"]),
                    new("Brand Designer", ["brand identity", "typography", "colour theory", "Illustrator"]),
                    new("Visual Designer", ["visual communication", "typography", "layout", "Adobe Creative Suite"]),
                    new("Design Team Leader", ["team leadership", "artistic direction", "mentoring", "stakeholder management"]),
                    new("Print Designer", ["InDesign", "print production", "CMYK", "pre-press"]),
                    new("Art Director", ["artistic direction", "creative strategy", "team leadership", "campaign development"]),
                    new("Motion Designer", ["After Effects", "animation", "video editing", "storytelling"]),
                    new("Creative Director", ["creative leadership", "brand strategy", "campaign direction", "team management"]),
                    new("Interaction Designer", ["interaction design", "prototyping", "Figma", "user flows"]),
                    new("Design Systems Engineer", ["design tokens", "component libraries", "Figma", "Storybook"]),
                    new("Illustrator / Designer", ["illustration", "Illustrator", "Procreate", "hand-drawn and digital"]),
                    new("Content Designer", ["content strategy", "UX writing", "information architecture", "plain language"]),
                    new("Design Researcher", ["user research", "usability testing", "synthesis", "personas"]),
                ]
            },
        ];

        public static readonly List<string> JobLevelPrefixes =
        [
            "Senior",
            "Snr.",
            "Junior",
            "Jr.",
            "Graduate",
            "Trainee",
            "Experienced",
            "Head of",
            "Chief",
            "Skilled",
            "Assistant",
            "VP",
            "Consultant",
            "Specialist",
            "Associate",
            "Principal",
            "Motivated",
            "Lead"
        ];

        /// <summary>Suffixes that imply a specific work pattern (suffix text, work pattern value).</summary>
        public static readonly List<(string Suffix, string WorkPattern)> WorkPatternSuffixes =
        [
            (" (Remote)", "Remote"),
            (" - Work From Home", "Remote"),
            (" (Hybrid)", "Hybrid"),
            (" - Hybrid Working", "Hybrid"),
        ];

        /// <summary>Suffixes that modify the job title only, with no work-pattern implication.</summary>
        public static readonly List<string> JobSuffixes =
        [
            " (Graduate Level)",
            " - Entry Level",
            " Assistant",
            " Agent",
            " Director",
            " Lead",
            " Manager",
            " Specialist",
        ];

        public static readonly List<string> JobTypes =
        [
            "Full Time",
            "Part Time",
            "Contract"
        ];

        public static readonly List<Country> Countries =
        [
            new Country()
            {
                Name = "United States",
                Regions =
                [
                    new() {
                        Name = "New York",
                        Cities =
                        [
                            new() { Name = "New York", Lat = 40.730610, Lng = -73.935242 },
                            new() { Name = "Bronx", Lat = 40.8467, Lng = -73.8786 },
                            new() { Name = "Queens", Lat = 40.7282, Lng = -73.7949 },
                            new() { Name = "Harlem", Lat = 40.8116, Lng = -73.9465 },
                            new() { Name = "Manhattan", Lat = 40.7831, Lng = -73.9712 },
                            new() { Name = "Buffalo", Lat = 42.8864, Lng = -78.8784 },
                            new() { Name = "Rochester", Lat = 43.1566, Lng = -77.6088 }
                        ]
                    },
                    new() {
                        Name = "Texas",
                        Cities =
                        [
                            new() { Name = "Houston", Lat = 29.7604, Lng = 95.3698 },
                            new() { Name = "Austin", Lat = 30.2672, Lng = 97.7431 },
                            new() { Name = "Dallas", Lat = 32.7767, Lng = 96.7970 },
                            new() { Name = "Fort Worth", Lat = 32.7555, Lng = 97.3308 },
                            new() { Name = "Amarillo", Lat = 35.2219, Lng = 101.8313 },
                            new() { Name = "El Paso", Lat = 31.7619, Lng = 106.4850 },
                            new() { Name = "Arlington", Lat = 32.7357, Lng = 97.1081 },
                            new() { Name = "Frisco", Lat = 33.1507, Lng = 96.8236 },
                            new() { Name = "Lubbock", Lat = 33.5779, Lng = 101.8552 },
                            new() { Name = "Plano", Lat = 33.0198, Lng = 96.6989 }
                        ]

                    },
                    new() {
                        Name = "California",
                        Cities =
                        [
                            new() { Name = "Los Angeles", Lat = 34.0522, Lng = -118.2437 },
                            new() { Name = "San Francisco", Lat = 37.7749, Lng = -122.4194 },
                            new() { Name = "San Diego", Lat = 32.7157, Lng = -117.1611 },
                            new() { Name = "Irvine", Lat = 33.6846, Lng = -117.8265 },
                            new() { Name = "Sacramento", Lat = 38.5816, Lng = -121.4944 },
                            new() { Name = "San Jose", Lat = 37.3382, Lng = -121.8863 },
                            new() { Name = "Mountain View", Lat = 37.3861, Lng = -122.0839 },
                            new() { Name = "Fresno", Lat = 36.7378, Lng = -119.7871 },
                            new() { Name = "Long Beach", Lat = 33.7701, Lng = -118.1937 },
                            new() { Name = "Santa Barbara", Lat = 34.4208, Lng = -119.6982 }
                        ]
                    },
                    new() {
                        Name = "Oregon",
                        Cities =
                        [
                            new() { Name = "Portland", Lat = 45.5152, Lng = -122.6784 },
                            new() { Name = "Salem", Lat = 44.9429, Lng = -123.0351 },
                            new() { Name = "Eugene", Lat = 44.0521, Lng = -123.0868 }
                        ]
                            },
                    new() {
                        Name = "Florida",
                        Cities =
                        [
                            new() { Name = "Miami", Lat = 25.7617, Lng = -80.1918 },
                            new() { Name = "Orlando", Lat = 28.5383, Lng = -81.3792 },
                            new() { Name = "Tampa", Lat = 27.9506, Lng = -82.4572 },
                            new() { Name = "Jacksonville", Lat = 30.3322, Lng = -81.6557 },
                            new() { Name = "Naples", Lat = 26.1420, Lng = -81.7948 },
                            new() { Name = "Destin", Lat = 30.3935, Lng = -86.4958 }
                        ]

                            },
                    new() {
                        Name = "Arizona",
                        Cities =
                        [
                            new() { Name = "Phoenix", Lat = 33.4484, Lng = -112.0740 },
                            new() { Name = "Tucson", Lat = 32.2226, Lng = -110.9747 },
                            new() { Name = "Mesa", Lat = 33.4152, Lng = -111.8315 },
                            new() { Name = "Yuma", Lat = 32.6927, Lng = -114.6277 },
                            new() { Name = "Gilbert", Lat = 33.3528, Lng = -111.7890 }
                        ]
                    },
                    new() {
                        Name = "Michigan",
                        Cities =
                        [
                            new() { Name = "Detroit", Lat = 42.3314, Lng = -83.0458 },
                            new() { Name = "Lansing", Lat = 42.7325, Lng = -84.5555 },
                            new() { Name = "Ann Arbor", Lat = 42.2808, Lng = -83.7430 },
                            new() { Name = "Kalamazoo", Lat = 42.2917, Lng = -85.5872 },
                        ]

                            },
                    new() {
                        Name = "Colorado",
                        Cities =
                        [
                            new() { Name = "Denver", Lat = 39.7392, Lng = -104.9903 },
                            new() { Name = "Aspen", Lat = 39.1911, Lng = -106.8175 },
                            new() { Name = "Boulder", Lat = 40.0149, Lng = -105.2705 }
                        ]

                            },
                    new() {
                        Name = "Utah",
                        Cities =
                        [
                            new() { Name = "Salt Lake City", Lat = 40.7608, Lng = -111.8910 },
                            new() { Name = "Ogden", Lat = 41.2230, Lng = -111.9738 }
                        ]
                    },
                    new() {
                        Name = "Kentucky",
                        Cities =
                        [
                            new() { Name = "Lexington", Lat = 38.0406, Lng = -84.5037 },
                            new() { Name = "Frankfort", Lat = 38.2009, Lng = -84.8733 },
                            new() { Name = "Bell City", Lat = 36.9251, Lng = -88.5618 }, // Assuming Bell City refers to Bell County area
                            new() { Name = "Somerset", Lat = 37.0920, Lng = -84.6041 }
                        ]
                    },
                    new() {
                        Name = "Wisconsin",
                        Cities =
                        [
                            new() { Name = "Madison", Lat = 43.0731, Lng = -89.4012 },
                            new() { Name = "Green Bay", Lat = 44.5133, Lng = -88.0133 },
                            new() { Name = "Kenosha", Lat = 42.5847, Lng = -87.8212 }
                        ]
                    },
                    new() {
                        Name = "Georgia",
                        Cities =
                        [
                            new() { Name = "Atlanta", Lat = 33.7490, Lng = -84.3880 },
                            new() { Name = "Savannah", Lat = 32.0809, Lng = -81.0912 },
                            new() { Name = "Athens", Lat = 33.9519, Lng = -83.3576 }
                        ]

                            },
                    new() {
                        Name = "Maryland",
                        Cities =
                        [
                             new() { Name = "Baltimore", Lat = 39.2904, Lng = -76.6122 }
                        ]
                    },
                    new() {
                        Name = "Nevada",
                        Cities =
                        [
                            new() { Name = "Las Vegas", Lat = 36.1699, Lng = -115.1398 },
                            new() { Name = "Reno", Lat = 39.5296, Lng = -119.8138 },
                            new() { Name = "Carson City", Lat = 39.1638, Lng = -119.7674 }
                        ]
                    },
                    new() {
                        Name = "Illinois",
                        Cities =
                        [
                            new() { Name = "Chicago", Lat = 41.8781, Lng = -87.6298 },
                            new() { Name = "Springfield", Lat = 39.7817, Lng = -89.6501 }
                        ]
                    }
                 ]
            },
            new Country()
            {
                Name = "United Kingdom",
                Regions =
                [
                    new()
                    {
                        Name = "Greater London",
                        Cities =
                        [
                            new() { Name = "London", Lat = 51.5074, Lng = -0.1278 },
                            new() { Name = "Barking", Lat = 51.5363, Lng = 0.0810 },
                            new() { Name = "Brent", Lat = 51.5673, Lng = -0.2711 },
                            new() { Name = "Croydon", Lat = 51.3762, Lng = -0.0982 },
                            new() { Name = "Ealing", Lat = 51.5250, Lng = -0.3415 },
                            new() { Name = "Harrow", Lat = 51.5806, Lng = -0.3414 },
                            new() { Name = "Richmond", Lat = 51.4613, Lng = -0.3037 }
                        ]
                    },
                    new()
                    {
                        Name = "Merseyside",
                        Cities =
                        [
                            new() { Name = "Liverpool", Lat = 53.4084, Lng = -2.9916 },
                            new() { Name = "Southport", Lat = 53.6458, Lng = -3.0101 },
                            new() { Name = "Wirral", Lat = 53.3723, Lng = -3.0738 },
                            new() { Name = "Huyton", Lat = 53.4115, Lng = -2.8394 },
                            new() { Name = "Aigburth", Lat = 53.3641, Lng = -2.9203 },
                            new() { Name = "Croxteth", Lat = 53.4486, Lng = -2.8976 },
                            new() { Name = "Formby", Lat = 53.5534, Lng = -3.0712 },
                            new() { Name = "Crosby", Lat = 53.4761, Lng = -3.0255 }
                        ]
                    },
                    new()
                    {
                        Name = "Lancashire",
                        Cities =
                        [
                            new() { Name = "Manchester", Lat = 53.4808, Lng = -2.2426 },
                            new() { Name = "Bolton", Lat = 53.5769, Lng = -2.4282 },
                            new() { Name = "Bury", Lat = 53.5933, Lng = -2.2966 },
                            new() { Name = "Rochdale", Lat = 53.6177, Lng = -2.1553 },
                            new() { Name = "Blackburn", Lat = 53.7486, Lng = -2.4827 },
                            new() { Name = "Preston", Lat = 53.7632, Lng = -2.7031 }
                        ],
                    },
                        new()
                        {
                            Name = "Yorkshire",
                            Cities =
                            [
                                new() { Name = "Leeds", Lat = 53.8008, Lng = -1.5491 },
                                new() { Name = "Sheffield", Lat = 53.3811, Lng = -1.4701 },
                                new() { Name = "Scarborough", Lat = 54.2831, Lng = -0.3998 },
                                new() { Name = "Grimsby", Lat = 53.5676, Lng = -0.0808 },
                                new() { Name = "Bradford", Lat = 53.7959, Lng = -1.7594 },
                                new() { Name = "Malton", Lat = 54.1372, Lng = -0.7974 },
                                new() { Name = "Huddersfield", Lat = 53.6455, Lng = -1.7850 },
                            ]
                        },
                        new()
                        {
                            Name = "Scotland",
                            Cities =
                            [
                                new() { Name = "Edinburgh", Lat = 55.9533, Lng = -3.1883 },
                                new() { Name = "Glasgow", Lat = 55.8642, Lng = -4.2518 },
                                new() { Name = "Stirling", Lat = 56.1165, Lng = -3.9369 },
                                new() { Name = "Aberdeen", Lat = 57.1497, Lng = -2.0943 },
                                new() { Name = "Perth", Lat = 56.3952, Lng = -3.4314 },
                                new() { Name = "Dundee", Lat = 56.4620, Lng = -2.9707 },
                                new() { Name = "Ayr", Lat = 55.4586, Lng = -4.6292 },
                            ]
                        },
                        new()
                        {
                            Name = "Wales",
                            Cities =
                            [
                                new() { Name = "Cardiff", Lat = 51.4816, Lng = -3.1791 },
                                new() { Name = "Newport", Lat = 51.5842, Lng = -2.9977 },
                                new() { Name = "Swansea", Lat = 51.6214, Lng = -3.9436 },
                                new() { Name = "Bangor", Lat = 53.2287, Lng = -4.1309 },
                                new() { Name = "Wrexham", Lat = 53.0430, Lng = -2.9925 },
                            ]
                        },
                        new()
                        {
                            Name = "Northern Ireland",
                            Cities =
                            [
                                new() { Name = "Belfast", Lat = 54.5973, Lng = -5.9301 },
                                new() { Name = "Derry", Lat = 54.9966, Lng = -7.3086 },
                                new() { Name = "Armagh", Lat = 54.3503, Lng = -6.6528 },
                                new() { Name = "Newry", Lat = 54.1753, Lng = -6.3490 },
                                new() { Name = "Omagh", Lat = 54.6000, Lng = -7.3000 },
                            ]
                        }
                    ]
            },
            new Country()
            {
                Name = "Mexico",
                Regions =
                [
                    new()
                    {
                        Name = "Yucatan",
                        Cities =
                        [
                            new() { Name = "Merida", Lat = 20.9674, Lng = -89.5926 },
                            new() { Name = "Valladolid", Lat = 20.6870, Lng = -88.2025 },
                            new() { Name = "Uxmal", Lat = 20.3596, Lng = -89.7680 },
                            new() { Name = "Espita", Lat = 21.0151, Lng = -88.2998 },
                        ]
                    },
                    new()
                    {
                        Name = "Jalisco",
                        Cities =
                        [
                            new() { Name = "Guadalajara", Lat = 20.6597, Lng = -103.3496 },
                            new() { Name = "Puerto Vallarta", Lat = 20.6534, Lng = -105.2253 },
                        ]
                    },
                    new()
                    {
                        Name = "Nuevo Leon",
                        Cities =
                        [
                            new() { Name = "Monterrey", Lat = 25.6866, Lng = -100.3161 },
                            new() { Name = "Linares", Lat = 24.8572, Lng = -99.5675 },
                            new() { Name = "Juarez", Lat = 25.6333, Lng = -100.0833 },
                            new() { Name = "Mina", Lat = 26.1817, Lng = -100.6667 },
                            new() { Name = "Santiago", Lat = 25.4244, Lng = -100.1333 },
                        ]
                    }
                ]
            },
            new Country()
            {
                Name = "Canada",
                Regions =
                [
                    new()
                    {
                        Name = "Alberta",
                        Cities =
                        [
                            new() { Name = "Calgary", Lat = 51.0447, Lng = -114.0719 },
                            new() { Name = "Edmonton", Lat = 53.5461, Lng = -113.4938 },
                            new() { Name = "Lethbridge", Lat = 49.6942, Lng = -112.8327 }, // Corrected "Letheridge" to "Lethbridge"
                            new() { Name = "Red Deer", Lat = 52.2681, Lng = -113.8112 },
                            new() { Name = "Camrose", Lat = 53.0168, Lng = -112.8158 },
                            new() { Name = "Leduc", Lat = 53.2594, Lng = -113.5497 },
                        ]
                    },
                    new()
                    {
                        Name = "British Columbia",
                        Cities =
                        [
                            new() { Name = "Vancouver", Lat = 49.2827, Lng = -123.1207 },
                            new() { Name = "Victoria", Lat = 48.4284, Lng = -123.3656 },
                            new() { Name = "Kelowna", Lat = 49.8880, Lng = -119.4960 },
                        ]
                    },
                    new()
                    {
                        Name = "Ontario",
                        Cities =
                        [
                            new() { Name = "Toronto", Lat = 43.6532, Lng = -79.3832 },
                            new() { Name = "Hamilton", Lat = 43.2557, Lng = -79.8711 },
                            new() { Name = "Windsor", Lat = 42.3149, Lng = -83.0364 },
                            new() { Name = "Thunder Bay", Lat = 48.3809, Lng = -89.2477 },
                            new() { Name = "Markham", Lat = 43.8563, Lng = -79.3370 },
                            new() { Name = "Oshawa", Lat = 43.8975, Lng = -78.8658 },
                        ]
                    }
                ]
            }
        ];

        private static readonly string[] LoremIpsumWords =
        [
            "lorem", "ipsum", "dolor", "sit", "amet", "working", "work",
            "organised", "elit", "sed", "diam", "professional", "nibh", "dedicated",
            "tincidunt", "ut", "laoreet", "dolore", "you will", "office", "computer",
            "voluptatem", "et", "autem", "dignissimos", "vero", "sapiente", "a",
            "reiciendis", "vero", "rerum", "tincidunt", "lectus", "enim", "venenatis",
            "ligula", "id", "quisque", "impressive", "eros", "elit", "aliquam", "tincidunt",
            "conscientious", "hard working", "communication skills", "working", "computer",
            "driving licence", "laptop", "environment", "team work", "office", "essential",
            "skills", "computer work", "service", "effective", "learning", "help", "Microsoft word",
            "training", "dedicated", "rewards", "renumeration", "salary", "travel", "car", "educated", "qualifications",
            "communication", "problem-solving", "customer", "organised", "skills", "adbium", "duties",
            "fast", "strong", "assist", "required", "license", "service", "duties", "incididunt",
            "culpa", "sunt", "laborum", "nulla", "sint", "anum", "id", "enum", "nisi", "ut", "Microsoft",
            "exercitation", "consectetur", "commodo", "fringilla", "ullamcorper", "blandit", "elementum",
            "tempus", "vestibulum", "fermentum", "habitant", "imperdiet", "erat", "adipiscing", "sales", "competitive",
            "fast", "exciting", "social", "fast moving", "hard working", "exciting", "environment", "teamwork",
            "driving", "customer", "enterpise", "analytical", "in", "the", "with", "may", "opportunity", "environment", "office life",
            "success driven", "candidate", "Natoque", "nisl", "orci", "at", "ac", "amet", "egestas", "ullamcorper", "aenean", "venenatis", "innovative"
        ];

        private static readonly List<string> list =
        [
            "We are looking for a detail-oriented {0} to assist in our growing {1} team located in {2}.",
            "{3} are looking for an experienced, motivated, and detail-oriented individual to join our {1} team in {2} as a {0}.",
            "We are looking for a highly motivated and organized individual to join our {2} team as a {0}! You will be working in {1} to deliver world class solutions.",
            "{3} are looking for an experienced and organized professional to join our {1} team in the position of {0}.",
            "We are on the look out for a {0} to help grow our {1} team in {2}.",
            "{3} seek a {0} to work in our {1} department to help deliver exciting new products globally.",
            "We are looking for a master multi-tasker {0} with excellent communication skills and an upbeat attitude. You will be working in our vibrant {2} office.",
            "We are looking to hire a talented {0} to help us develop our growing portfolio of assets across {2} and beyond. You will be a member of our vibrant {1} team, working alongside them to deliver value to our customers.",
            "{3} are searching for an organized, attentive {0} to provide exceptional service to our customers by handling a variety of tasks.",
            "We are looking to hire a {0} with excellent organizational and analytical skills to work in our {2} office.",
            "We are seeking an expert {0} with a knack for getting to grips with complex systems. You will help lead our {1} team to deliver world-class results across the industry.",
            "The {1} team at {3} are looking for a positive-minded {0} to schedule and coordinate events for us in {2} and beyond.",
            "We are expanding our growing {2} team and are looking for a {0} to help us to achieve our goals. You will head up our {1} department and work closely to deliver success.",
            "Are you a capable {0} fast-learner wanting to look to the next challenge in your career? Fancy working on {1}?",
            "Do you see yourself as part of a fast-growing team working for {3}? Then we are looking for a {0}!",
            "{3} are searching for proactive {0} professionals who are passionate about their job. You will be working with our {1} team to deliver results.",
            "Are you a capable {0}? Then you could soon be embarking on a new {1} career with {3}!",
            "Want to take the next step in your career? Then {3} have the ideal opportunity for a bright {0}.",
            "We are hiring a {0} so we can continue to provide our world-beating services in {1}.",
            "Are you a {0} with the drive to succeed? In that case, join our amazing team of people who...",
            "We are hiring a {0} with a will to succeed. If you meet that requirement then...",
            "Could you be the {0} we are looking for? Do you have the drive to succeed in a global {1} team?",
            "We're on the lookout for talented {0} with a will to succeed in a competitive marketplace. Working in our vibrant {2} office, you will work closely with members of the {1} team to deliver success.",
            "Looking to hire a {0} with a passion for succeeding. Could you be the person to deliver the promises we make?",
            "{3} are seeking a highly motivated {0} to work within our {1} team.",
            "Want to work in {1} to deliver world class results? Then join our team at {3} where we offer competitive salary and great working conditions.",
            "Join our {2} office and be part of our successful {1} team as we grow and develop. Join us on our journey in your career as a {0}!",
            "{3}, a pioneering leader in {1}, is excited to announce an opening for a dynamic new team member to join our innovative workforce in {2}.",
            "Join the {3} family as a {0}, where we blend tradition with technology to create exceptional solutions for the modern age.",
            "At {3}, we're not just building a {1} team; we're nurturing future industry leaders ready to make a substantial impact.",
            "Are you ready for a new challenge? {3} is seeking passionate individuals who thrive in fast-paced, collaborative environments.",
            "Embark on a career journey with {3} in {2}, where your skills will be challenged and your professional growth fostered.",
            "{3} is calling for motivated individuals to join our {2} team and help us push the boundaries of what's possible in {1}."
        ];

        private static readonly List<string> RandomIntroSentences = list;

        private static readonly List<string> RandomSentences =
        [
            "The successful candidate will have strong interpersonal and communication skills, as well as an ability to work independently or as part of a team. They should be comfortable working in a fast-paced environment and must have a demonstrated ability to handle multiple tasks simultaneously. If you are interested in joining our team, please apply today.",
            "The successful candidate will possess excellent communication and organizational skills, and a passion for success. An ability to work in a fast-paced environment and think on their feet is essential.",
            "The successful candidate must have excellent communication and problem-solving skills, as well as a strong work ethic. The ideal candidate will have experience in the relevant field and be able to work independently with minimal direction. We offer a competitive salary and benefits.",
            "To be successful you should possess a thorough understanding of effective practices. Our ideal candidate will be able to integrate into our team.",
            "You will be part of our team that helps deliver success across the industry.",
            "You will also be responsible for a variety of tasks that you will find challenging.",
            "You should demonstrate sound knowledge of the relevant discipline and be able to anticipate and solve problems",
            "Your expertise in our industry will enable you to develop solutions to complex problems.",
            "You will be hard working and a team player",
            "You will ideally be a graduate with at least 2-4 years experience in our industry.",
            "Ideally you will have the ability to focus under pressure and meet deadlines.",
            "You will exhibit strong multitasking abilities.",
            "Meeting with the team to determine product parameters.",
            "Conducting quality assurance and designing performance tests using the new testing procedures.",
            "Training the staff and providing technical support when needed.",
            "Preparing test reports for management.",
            "Be capable of solving problems and delivering solutions.",
            "Require excellent knowledge of Word, Excel and Office 365 suite.",
            "Have a good understand of problem solving and delivery value for money to our clients.",
            "This is an excellent opportunity for a hard-working graduate.",
            "You will be working with some of the best people in the country, solving difficult problems.",
            "A great opportunity to develop your skills and become a leading proponent in this sector.",
            "This is a fantastic opportunity to work with one of the biggest organisations in the world.",
            "The ideal candidate will be able to work hard and deliver results on time and to budget.",
            "Creating value for the company",
            "Solving problems and shaping the future.",
            "Leading the world in the development of products",
            "An integral part of the team",
            "Delivering value across all our sectors",
            "Solving problems and helping deliver value",
            "Enhancing our core product offering across multiple divisions",
            "The ideal candidate will have a lot of experience in this field and will be able to deliver solutions to us.",
            "Do you want to be part of a successful team? Have you a desire to win? Can you get results?",
            "Working with industry recognised talent to build world class solutions"
        ];

        private static readonly List<string> Requirements =
        [
            "Bachelor's degree or equivalent industry qualification.",
            "Good problem-solving skills.",
            "Ability to troubleshoot and think out of the box.",
            "High-level technical writing skills.",
            "Superb analytical, problem-solving, and critical thinking skills.",
            "Ability to make decisions under pressure.",
            "Great attention to detail and organizational skills.",
            "Proficiency in MS Office.",
            "Relevant license may be required.",
            "Strong communication skills.",
            "Flexibility to work evenings, weekends, and holidays.",
            "Experience may be beneficial.",
            "Great management and leadership skills.",
            "Ability to work under pressure in a fast-paced environment.",
            "Superb organizational and time management skills.",
            "The ability to work as part of a team.",
            "Communication skills and excellent English",
            "A recognised qualification",
            "At least graduate level with previous experience",
            "The ability to work to deadlines and solve problems",
            "Knowledge of Salesforce, Hubspot or other platforms",
            "A clean driving licence",
            "A higher level degree or other industry recognised qualification",
            "Excellent communication skills",
            "Experience of working in the sector",
            "A proven track-record of success",
            "5 years experience as a minimum",
            "Experience of working in sector essential",
            "Communication Skills: Ability to effectively communicate both verbally and in writing.",
            "Teamwork: Capability to work well in a team environment, showing cooperation and support for colleagues.",
            "Problem-Solving Skills: Aptitude for identifying problems and developing creative solutions.",
            "Adaptability: Willingness and ability to adapt to changing circumstances and new challenges.",
            "Time Management: Skill in managing time effectively, prioritizing tasks, and meeting deadlines.",
            "Technical Proficiency: Basic understanding of relevant technology and willingness to learn new technical skills as required.",
            "Attention to Detail: Ability to perform tasks with a high level of accuracy and attention to detail.",
            "Interpersonal Skills: Strong interpersonal skills, including the ability to relate and work well with people from diverse backgrounds and cultures.",
            "Initiative and Self-Motivation: Ability to work independently with minimal supervision and take initiative in completing tasks and pursuing goals.",
            "Customer Service Orientation: If applicable, a strong orientation towards providing excellent service to customers or clients.",
            "Flexibility: Willingness to take on varied tasks and roles as needed within the organization.",
            "Ethical Conduct: Strong ethical standards and integrity in all aspects of work.",
            "Continuous Learning: A commitment to continuous personal and professional development.",
            "Resilience: Ability to cope with setbacks and maintain a positive attitude under pressure."
        ];

        private static readonly List<string> Offers =
        [
            "Flexible Working",
            "Pension and benefits",
            "25 Days annual leave",
            "Training opportunities",
            "Fast track",
            "Healthcare insurance",
            "Company car and insurance",
            "The option to work hybrid",
            "Learning and development opportunities",
            "The chance to travel",
            "Opportunities to grow",
            "Flexible working environment",
            "Company pension",
            "Paid annual leave and holiday benefits",
            "A stable working environment – we invest in our care team",
            "Refer a friend bonus!",
            "24/7 on call clinical manager support",
            "Career advancement support including ongoing training and scholarships",
            "Comprehensive benefits package including paid time off, health, dental, and vision."
        ];

        internal static readonly List<string> WorkPattern =
        [
            "Hybrid",
            "Remote",
            "On-Site",
            "On-Site",
            "On-Site"
        ];

        internal static readonly List<string> Divisions =
        [
            "Sales",
            "Operations",
            "Technology",
            "Finance",
            "Human Resources",
            "Marketing",
            "Research & Development",
            "Customer Success"
        ];

        private static readonly List<string> BonusHeadings =
        [
            "What is Involved?",
            "What you will be doing",
            "How you fit in",
            "What you get",
            "What we offer",
            "You will need",
            "What we offer you",
            "About the role",
        ];

        internal static string GenerateJobDescription(Team team, JobTitle jobTitle, List<FakeLocation> locations, Random rnd, string companyName = "We")
        {
            var location = locations.FirstOrDefault() ?? new FakeLocation();

            var description = new StringBuilder();

            description.Append("<p>").AppendFormat(RandomIntroSentences.RandomElement(rnd) ?? "<p>Blah Blah</p>", jobTitle.Name.ToLower(), team.Name.ToLower(), location.City, companyName).Append(' ');

            for (int i = 0; i < rnd.Next(2, 4); i++)
            {
                description.Append(RandomSentences.RandomElement(rnd)).Append(' ');
                description.AppendFormat("{0}, ", team.Keywords.RandomElement(rnd));
            }

            description.Append("</p>");

            description.Append("<h3>Requirements</h3>");
            description.Append("<ul>");

            if (jobTitle.Keywords == null)
            {
                if (jobTitle.Name.InvariantContains("manager"))
                {
                    jobTitle.Keywords = ["Leadership", "People Management", "Executive"];
                }
                else if (jobTitle.Name.InvariantContains("finance"))
                {
                    jobTitle.Keywords = ["Accounting", "Excel", "Spreadsheets"];
                }
                else if (jobTitle.Name.InvariantContains("sales"))
                {
                    jobTitle.Keywords = ["Calling", "Client Facing"];
                }
                else if (jobTitle.Name.InvariantContains("marketing"))
                {
                    jobTitle.Keywords = ["PPC", "Social Media"];
                }
            }

            if (jobTitle.Keywords != null && jobTitle.Keywords.Any())
            {
                foreach (var keyword in jobTitle.Keywords)
                {
                    description.Append("<li>").Append(keyword).Append("</li>");
                }
            }

            List<string?> selected = [];

            for (int i = 0; i < rnd.Next(3, 7); i++)
            {
                var requirement = Requirements.RandomElement(rnd);

                if (!selected.Contains(requirement))
                {
                    selected.Add(requirement);
                    description.Append("<li>").Append(requirement).Append("</li>");
                }
            }

            description.Append("</ul>");

            description.Append(LoremIpsum(rnd, numParagraphs: rnd.Next(1, 2)));

            if (rnd.Next(0, 5) == 1)
            {
                description.AppendFormat("<h3>{0}</h3>", BonusHeadings.RandomElement());
                description.Append("<ul>");

                selected = [];

                for (int i = 0; i < rnd.Next(2, 5); i++)
                {
                    var offer = Offers.RandomElement(rnd);

                    if (!selected.Contains(offer))
                    {
                        selected.Add(offer);
                        description.Append("<li>").Append(offer).Append("</li>");
                    }
                }

                description.Append("</ul>");
            }

            description.Append(LoremIpsum(rnd, numParagraphs: rnd.Next(1, 2)));

            if (rnd.Next(0, 5) == 1)
            {
                description.AppendFormat("<h3>{0}</h3>", BonusHeadings.RandomElement());
                description.Append("<ul>");

                selected = [];

                for (int i = 0; i < rnd.Next(3, 6); i++)
                {
                    var sentence = RandomSentences.RandomElement(rnd);

                    if (!selected.Contains(sentence))
                    {
                        selected.Add(sentence);
                        description.Append("<li>").Append(sentence).Append("</li>");
                    }
                }

                description.Append("</ul>");
            }

            if (rnd.Next(0, 5) == 1)
            {
                description.Append(LoremIpsum(rnd, numParagraphs: rnd.Next(1, 2)));
            }

            return description.ToString();
        }

        private static string LoremIpsum(Random rnd, int minWords = 5, int maxWords = 20, int minSentences = 2, int maxSentences = 6, int numParagraphs = 4)
        {
            int numSentences = rnd.Next(maxSentences - minSentences) + minSentences + 1;
            int numWords = rnd.Next(maxWords - minWords) + minWords + 1;

            var result = new StringBuilder();

            for (int p = 0; p < numParagraphs; p++)
            {
                result.Append("<p>");

                for (int s = 0; s < numSentences; s++)
                {
                    for (int w = 0; w < numWords; w++)
                    {
                        string word = LoremIpsumWords[rnd.Next(LoremIpsumWords.Length)];

                        if (w > 0)
                        {
                            result.Append(' ');
                        }
                        else
                        {
                            word = textInfo.ToTitleCase(word);
                        }

                        result.Append(word);
                    }

                    result.Append(". ");
                }

                result.Append("</p>");
            }

            return result.ToString();
        }
    }
}
