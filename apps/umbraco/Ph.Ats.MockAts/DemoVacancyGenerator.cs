using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Models;

namespace Ph.Ats.MockAts
{
    /// <summary>
    /// Gets some fixed vacancies used in demoing
    /// </summary>
    public static class DemoVacancyGenerator
    {
        public static List<FakeVacancy> GetVacanciesForDemo(Random rnd)
        {
            List<FakeVacancy> vacancies = [];
            var chicagoLocation = new[] { new FakeLocation() { Country = "United States", Region = "Illinois", City = "Chicago", Point = new LatLng(41.8781, -87.6298) } };
            var sanFranciscoLocation = new[] { new FakeLocation() { Country = "United States", Region = "California", City = "San Francisco", Point = new LatLng(37.7749, -122.4194) } };
            var buffaloLocation = new[] { new FakeLocation() { Country = "United States", Region = "New York", City = "Buffalo", Point = new LatLng(42.8864, -78.8784) } };
            var londonLocation = new[] { new FakeLocation() { Country = "United Kingdom", Region = "Greater London", City = "London", Point = new LatLng(51.5074, -0.1278) } };

            var onSiteWorkPattern = "On-Site";

            FakeTeam[] SoftwareFrontend() => [new FakeTeam { Name = "Software Engineering", SubTeam = "Frontend" }];
            FakeTeam[] SoftwareBackend() => [new FakeTeam { Name = "Software Engineering", SubTeam = "Backend" }];
            FakeTeam[] ClientSupportCustomerService() => [new FakeTeam { Name = "Client Support", SubTeam = "Customer Service" }];
            FakeTeam[] ExecutiveManagementHR() => [new FakeTeam { Name = "Executive Management", SubTeam = "Human Resources" }];
            FakeTeam[] ExecutiveManagementLeadership() => [new FakeTeam { Name = "Executive Management", SubTeam = "Leadership" }];
            FakeTeam[] ExecutiveManagementRetail() => [new FakeTeam { Name = "Executive Management", SubTeam = "Retail" }];
            FakeTeam[] ExecutiveManagementBackend() => [new FakeTeam { Name = "Executive Management", SubTeam = "Backend" }];
            FakeTeam[] OperationsClinical() => [new FakeTeam { Name = "Operations", SubTeam = "Clinical" }];

            // 1. Front-End Engineer (TF DEMO)
            JobTitle jobTitle = new("Front-End Engineer (TF DEMO)", ["JavaScript", "HTML", "CSS", "Svelt", "Node.js", "Git"]);
            var vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "r00407";
            vacancy.Title_Es = "Ingeniero Front-End (TF DEMO)";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>We are looking for a front-end engineer with an excellent understanding of information architecture and software design. The ideal candidate will have excellent knowledge of executing usability methodologies such as card sorting, heuristic evaluations, personas, and ethnographic interviewing. A good knowledge of HTML and CSS and a conceptual understanding of JavaScript is a requirement.</p><p>The candidate we are seeking will also have:</p>" +
                "<ul><li>Excellent attention to detail, and ability to create wire-frames, user flows, mock-ups and interactive design.</li><li>Excellent understanding of information architecture.</li><li>Excellent understanding of responsive design</li><li>A conceptual understanding of dynamic data structures</li><li>Ability to collaborate effectively with designers, back-end developers, and other stakeholders to create seamless user experiences</li><li>Hybrid working (part in office / part work from home) possible</li></ul>" + vacancy.Description;
            vacancy.Description_Es = "<p>Buscamos un ingeniero front-end con un excelente conocimiento de arquitectura de la información y diseño de software. El candidato ideal tendrá un dominio excepcional de metodologías de usabilidad como clasificación de tarjetas, evaluaciones heurísticas, creación de perfiles de usuario y entrevistas etnográficas. Se requiere un buen conocimiento de HTML y CSS, así como una comprensión conceptual de JavaScript.</p><p>El candidato que buscamos también deberá tener:</p>" +
            "<ul><li>Excelente atención al detalle y capacidad para crear wireframes, flujos de usuario, maquetas y diseños interactivos.</li><li>Excelente comprensión de la arquitectura de la información.</li><li>Excelente comprensión del diseño responsivo</li><li>Una comprensión conceptual de las estructuras de datos dinámicas</li><li>Capacidad para colaborar eficazmente con diseñadores, desarrolladores back-end y otras partes interesadas para crear experiencias de usuario fluidas.</li><li>Posibilidad de trabajo híbrido (parte en la oficina / parte desde casa)</li></ul>" + vacancy.Description;

            vacancy.ApplicationUrl = "https://beamery-dpt2.wd2.myworkdayjobs-impl.com/Global/job/Chicago/Front-End-Engineer--Trent-DEMO-_R-00407/apply";
            vacancy.Teams = SoftwareFrontend();
            vacancy.CreateDate = DateTime.Now.AddMinutes(-1);
            vacancy.WorkPattern = "Hybrid";
            vacancy.Salary = new Salary()
            {
                Currency = "USD",
                MinValue = 60000,
                MaxValue = 75000,
                Period = "yearly"
            };
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Engineering);
            vacancies.Add(vacancy);

            // 2. Senior HR Representative (TF Demo)
            jobTitle = new JobTitle("Senior HR Representative (TF Demo)", ["Human Resources", "People Management", "Resolution Management", "Team Skills", "Communication"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "r00405-3";
            vacancy.Title_Es = "Representante Senior de Recursos Humanos (TF Demo)";
            vacancy.Locations = [new FakeLocation() { Country = "United Kingdom", Region = "Greater London", City = "London", Point = new LatLng(51.509865, -0.118092) }];
            vacancy.Description = "<p>The Associate Relations Business Partner administers programs designed to establish and maintain effective associate relations through the uniform and equitable application of policies and procedures. This position is responsible for resolving associate relations matters and acts as a resource and advisor to associates and managers.</p>" +
                "<h3>Primary Responsibilities</h3><ul><li>Supports the Office of Associate Conduct in conducting associate relations investigations and the resolution of ongoing associate relations issues, such as complaints, disciplinary actions, and performance improvement plans</li><li>Works collaboratively with associates and department leadership in carrying out their responsibilities on associate relations matters</li></ul>" + vacancy.Description;
            vacancy.Description_Es = "<p>El/la responsable de relaciones con los empleados administra programas diseñados para establecer y mantener relaciones efectivas con los empleados mediante la aplicación uniforme y equitativa de políticas y procedimientos. Esta posición se encarga de resolver asuntos relacionados con los empleados y actúa como recurso y asesor/a para empleados y gerentes.</p>" +
       "<h3>Responsabilidades principales</h3><ul><li>Apoya a la Oficina de Conducta de los Asociados en la realización de investigaciones sobre relaciones laborales y la resolución de problemas continuos relacionados con los asociados, como quejas, medidas disciplinarias y planes de mejora del desempeño.</li><li>Trabaja en colaboración con los asociados y la dirección del departamento para el cumplimiento de sus responsabilidades en materia de relaciones laborales.</li></ul>" + vacancy.Description;

            vacancy.ApplicationUrl = "https://beamery-dpt2.wd2.myworkdayjobs-impl.com/Global/job/Dallas/Senior-HR-Representative--Trent-Demo-_R-00405-3/apply";
            vacancy.Teams = ExecutiveManagementHR();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.CreateDate = DateTime.Now;
            vacancy.Salary = new Salary
            {
                Currency = "GBP",
                MinValue = 45000,
                MaxValue = 73000,
                Period = "yearly"
            };
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Leadership);
            vacancies.Add(vacancy);

            // 3. Frontend Web Developer (Chicago)
            jobTitle = new JobTitle("Frontend Web Developer", ["JavaScript", "HTML", "CSS", "Bootstrap", "Angular.js", "React", "W3C Standards", "Accessibility"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "mjg2mtywmde4j";
            vacancy.Title_Es = "Desarrollador Web Frontend";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>Looking for a new challenge in front end development? We are currently seeking a skilled front end engineer to join our dynamic team in Chicago. As a front end engineer, you will be responsible for designing and developing intuitive, user-friendly interfaces that deliver an exceptional user experience across a variety of platforms and devices. If you are passionate about web development and have a keen eye for detail, we want to hear from you!</p>" +
                "<ul><li>Understanding of responsive design principles and experience developing mobile-first websites</li><li>Knowledge of web standards and cross-browser compatibility issues</li><li>Ability to collaborate effectively with designers, back-end developers, and other stakeholders to create seamless user experiences</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>¿Buscas un nuevo reto en el desarrollo front-end? Buscamos un ingeniero front-end con experiencia para unirse a nuestro dinámico equipo en Chicago. Como ingeniero front-end, serás responsable de diseñar y desarrollar interfaces intuitivas y fáciles de usar que ofrezcan una experiencia de usuario excepcional en diversas plataformas y dispositivos. Si te apasiona el desarrollo web y tienes buen ojo para los detalles, ¡queremos conocerte!</p>" +
    "<ul><li>Comprensión de los principios de diseño responsivo y experiencia en el desarrollo de sitios web mobile-first.</li><li>Conocimiento de los estándares web y problemas de compatibilidad entre navegadores.</li><li>Capacidad para colaborar eficazmente con diseñadores, desarrolladores de back-end y otras partes interesadas para crear experiencias de usuario fluidas.</li></ul>" + vacancy.Description;

            vacancy.Teams = SoftwareFrontend();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.Salary = new Salary
            {
                Currency = "USD",
                MinValue = 55000,
                MaxValue = 65000,
                Period = "yearly"
            };
            vacancy.CreateDate = DateTime.Now.AddMinutes(-2);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.None);
            vacancies.Add(vacancy);

            // 4. Developer (Front End)
            jobTitle = new JobTitle("Developer (Front End)", ["JavaScript", "HTML", "CSS", "Bootstrap", "Angular.js", "React", "W3C Standards", "Accessibility"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "mtkwotg4mti4ngo";
            vacancy.Title_Es = "Desarrollador (Front End)";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>Looking to take your front end engineering career to the next level? Our fast-growing company in Chicago is currently seeking a talented and experienced front end engineer to join our team.</p><p>In this role, you will work closely with our design and development teams to create visually stunning, responsive web interfaces that exceed our clients' expectations. You should be well-versed in front end web technologies, including HTML, CSS, JavaScript, and popular frameworks like React and Angular. If you have a passion for creating exceptional user experiences and thrive in a collaborative, fast-paced environment, we encourage you to apply!</p>" +
                "<ul><li>Strong problem-solving skills and ability to troubleshoot issues independently</li><li>Understanding of user interface and user experience design principles and ability to apply them in web development projects.</li><li>Ability to relay technical ideas to non-technical clients in a friendly manner.</li></ul>" + vacancy.Description;
            vacancy.Description_Es = "<p>¿Quieres impulsar tu carrera como ingeniero front-end? Nuestra empresa, en rápido crecimiento y ubicada en Chicago, busca un ingeniero front-end talentoso y con experiencia para unirse a nuestro equipo.</p><p>En este puesto, trabajarás estrechamente con nuestros equipos de diseño y desarrollo para crear interfaces web visualmente impresionantes y adaptables que superen las expectativas de nuestros clientes. Debes tener experiencia en tecnologías web front-end, incluyendo HTML, CSS, JavaScript y marcos populares como React y Angular. Si te apasiona crear experiencias de usuario excepcionales y prosperas en un entorno colaborativo y de ritmo rápido, ¡te animamos a que te inscribas!</p>" +
    "<ul><li>Sólida capacidad de resolución de problemas y habilidad para solucionar incidencias de forma independiente.</li><li>Comprensión de los principios de diseño de interfaz de usuario y experiencia de usuario, con capacidad para aplicarlos en proyectos de desarrollo web.</li><li>Capacidad para transmitir ideas técnicas a clientes no técnicos de manera amable.</li></ul>" + vacancy.Description;

            vacancy.Teams = SoftwareFrontend();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-3);
            vacancies.Add(vacancy);

            // 5. Frontend Software Developer
            jobTitle = new JobTitle("Frontend Software Developer", ["CSS", "Tailwind", "Bootstrap", "Next.js", "GULP", "Mobile Responsive"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "ndyxmdi4ndmn";
            vacancy.Title_Es = "Desarrollador de Software Frontend";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>Are you an experienced front end engineer looking for a new challenge in Chicago? We are a dynamic and innovative company seeking a highly skilled individual to join our team. Hybrid working available. As a front end engineer, you will play a critical role in developing user interfaces that are not only visually appealing, but also highly functional and intuitive. The ideal candidate will have a strong foundation in web development technologies, including HTML, CSS, JavaScript, and responsive design principles.</p><p>Experience with modern front end frameworks, such as React or Vue, is a plus. If you are a problem solver with a passion for creating exceptional web experiences, we invite you to submit your application today.</p>" + vacancy.Description;
            vacancy.Description_Es = "<p>¿Eres un ingeniero front-end con experiencia y buscas un nuevo reto en Chicago? Somos una empresa dinámica e innovadora que busca a una persona altamente cualificada para unirse a nuestro equipo. Ofrecemos trabajo híbrido. Como ingeniero front-end, desempeñarás un papel fundamental en el desarrollo de interfaces de usuario que no solo sean visualmente atractivas, sino también altamente funcionales e intuitivas. El candidato ideal tendrá una sólida base en tecnologías de desarrollo web, incluyendo HTML, CSS, JavaScript y principios de diseño responsivo.</p><p>La experiencia con frameworks front-end modernos, como React o Vue, es un plus. Si eres una persona resolutiva con pasión por crear experiencias web excepcionales, te invitamos a enviar tu solicitud hoy mismo.</p>" + vacancy.Description;
            vacancy.Teams = SoftwareFrontend();
            vacancy.WorkPattern = "Hybrid";
            vacancy.CreateDate = DateTime.Now.AddMinutes(-4);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Engineering);
            vacancies.Add(vacancy);

            // 6. Web Developer (Remote Illinois)
            jobTitle = new JobTitle("Web Developer (Remote Illinois)", ["Accessibility", "JavaScript", "React", "Mobile", "CSS", "Tailwind", "Bootstrap", "Git"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "mjyxmtgwmdkyx";
            vacancy.Title_Es = "Desarrollador Web (Remoto Illinois)";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>Are you a skilled web developer with a passion for creating exceptional user experiences? Our growing company is looking for a remote Web Developer based around Illinois. We are seeking a talented individual to join our team as a web developer. In this role, you will be responsible for designing, developing, and maintaining high-quality websites that meet our clients' needs and exceed their expectations. You should have a solid foundation in web development technologies, including HTML, CSS, JavaScript, and popular frameworks like React and Angular.</p><p>If you are a problem solver who enjoys working collaboratively in a fast-paced environment, we encourage you to apply for this exciting opportunity.</p>" +
                "<ul><li>Proficiency in HTML, CSS, and JavaScript</li><li>Understanding of responsive design principles and experience developing mobile-first websites</li><li>Familiarity with version control systems such as Git</li><li>Knowledge of web standards and cross-browser compatibility issues</li><li>Ability to collaborate effectively with designers, back-end developers, and other stakeholders to create seamless user experiences</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>¿Eres un desarrollador web experto con pasión por crear experiencias de usuario excepcionales? Nuestra empresa en crecimiento busca un Desarrollador Web remoto con base en Illinois. En este puesto, serás responsable de diseñar, desarrollar y mantener sitios web de alta calidad que satisfagan las necesidades de nuestros clientes y superen sus expectativas. Debes tener una base sólida en tecnologías de desarrollo web, incluyendo HTML, CSS, JavaScript y frameworks populares como React y Angular.</p><p>Si eres una persona resolutiva que disfruta trabajando de forma colaborativa en un entorno de ritmo rápido, te animamos a que te presentes a esta emocionante oportunidad.</p>" +
                "<ul><li>Competencia en HTML, CSS y JavaScript</li><li>Comprensión de los principios de diseño responsivo y experiencia en el desarrollo de sitios web mobile-first</li><li>Familiaridad con sistemas de control de versiones como Git</li><li>Conocimiento de los estándares web y problemas de compatibilidad entre navegadores</li><li>Capacidad para colaborar eficazmente con diseñadores, desarrolladores de back-end y otras partes interesadas</li></ul>" + vacancy.Description;

            vacancy.Teams = SoftwareFrontend();
            vacancy.WorkPattern = "Remote";
            vacancy.Salary = new Salary
            {
                Currency = "USD",
                MinValue = 67000,
                Period = "yearly"
            };
            vacancy.CreateDate = DateTime.Now.AddMinutes(-5);
            vacancies.Add(vacancy);

            // 7. Front-End Developer
            jobTitle = new JobTitle("Front-End Developer", ["Accessibility", "HTML", "W3C Standard", "JavaScript", "jQuery", "Mobile", "CSS", "Tailwind", "Bootstrap", "Git"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "mtuyodexmjiymww";
            vacancy.Title_Es = "Desarrollador Front-End";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>Looking for a challenging and rewarding career as a web developer in Chicago? Our dynamic and innovative company is currently seeking a skilled individual to join our team. As a web developer, you will be responsible for developing and maintaining responsive and engaging websites that meet our clients' business needs. You should have a deep understanding of web development technologies and frameworks, such as HTML, CSS, JavaScript, and popular front-end libraries like jQuery and Bootstrap.</p><p>In this role, you will collaborate with designers, project managers, and other developers to create seamless user experiences that are visually stunning and highly functional.</p><p>If you are a self-starter who enjoys problem-solving and is passionate about web development, we encourage you to apply for this exciting opportunity. We are looking for someone with a deep knowledge of web standards and cross-browser compatibility issues.</p>" + vacancy.Description;

            vacancy.Description_Es = "<p>¿Buscas una carrera desafiante y gratificante como desarrollador web en Chicago? Nuestra empresa dinámica e innovadora busca actualmente a una persona calificada para unirse a nuestro equipo. Como desarrollador web, serás responsable de desarrollar y mantener sitios web responsivos y atractivos que satisfagan las necesidades comerciales de nuestros clientes. Debes tener un conocimiento profundo de las tecnologías y marcos de desarrollo web, como HTML, CSS, JavaScript y bibliotecas front-end populares como jQuery y Bootstrap.</p><p>En este rol, colaborarás con diseñadores, gerentes de proyecto y otros desarrolladores para crear experiencias de usuario fluidas que sean visualmente impresionantes y altamente funcionales.</p><p>Si eres una persona proactiva que disfruta resolviendo problemas y te apasiona el desarrollo web, te animamos a postularte. Buscamos a alguien con un conocimiento profundo de los estándares web y problemas de compatibilidad entre navegadores.</p>" + vacancy.Description;

            vacancy.Teams = SoftwareFrontend();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-6);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.None);
            vacancies.Add(vacancy);

            // 8. Software Engineer (Bay Area)
            const string beameryConvert = "Beamery Convert Apply ";

            jobTitle = new JobTitle("Software Engineer", ["Java", "C#", "Python", "Object Orientated Programming"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "conv-softengxy123";
            vacancy.Title_Es = "Ingeniero de Software";
            vacancy.Locations = sanFranciscoLocation;
            vacancy.Description = "<p>We are seeking a highly skilled and motivated Software Engineer to join our dynamic team in The Bay. As a vital member of our technology department, you will have the opportunity to work on cutting-edge projects, developing, testing, and maintaining software applications that meet our business needs and exceed our clients' expectations.</p><H3>Responsibilities</h3><ul><li>Design, develop, and implement software solutions while ensuring high performance, reliability, and scalability.</li><li>Write clean, efficient, and well-documented code in one or more programming languages.</li><li>Collaborate with cross-functional teams to define, design, and ship new features.</li></ul>" + vacancy.Description;
            vacancy.Description_Es = "<p>Buscamos un ingeniero de software altamente cualificado y motivado para unirse a nuestro dinámico equipo en el Área de la Bahía. Como miembro clave de nuestro departamento de tecnología, tendrás la oportunidad de trabajar en proyectos de vanguardia, desarrollando, probando y manteniendo aplicaciones de software que satisfagan las necesidades de nuestro negocio y superen las expectativas de nuestros clientes.</p><H3>Responsabilidades</h3><ul><li>Diseñar, desarrollar e implementar soluciones de software garantizando un alto rendimiento, fiabilidad y escalabilidad.</li><li>Escribir código limpio, eficiente y bien documentado en uno o más lenguajes de programación.</li><li>Colaborar con equipos multifuncionales para definir, diseñar y lanzar nuevas funciones.</li></ul>" + vacancy.Description;

            vacancy.Teams = SoftwareBackend();
            vacancy.WorkPattern = "Hybrid";
            vacancy.Salary = new Salary
            {
                Currency = "USD",
                MinValue = 72000,
                Period = "yearly"
            };
            vacancy.AdditionalText = beameryConvert;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-7);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Engineering);
            vacancies.Add(vacancy);

            // 9. Customer Support Representative
            jobTitle = new JobTitle("Customer Support Representative", ["Help desk", "Telephone support", "Customer liaison", "Answering queries"]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "conv-custsup576x";
            vacancy.Title_Es = "Representante de Atención al Cliente";
            vacancy.Locations = londonLocation;
            vacancy.Description = "<p>We are currently looking for an enthusiastic and customer-oriented Customer Support Representative to join our growing team in the heart of London, UK. This role is crucial for ensuring customer satisfaction and loyalty by providing exceptional service and support through various communication channels, including phone, email, and live chat. As the first point of contact for our customers, you will play a key role in representing our brand and assisting with any issues or inquiries they may have.</p><H3>Responsibilities</h3><ul><li>Respond to customer inquiries promptly and professionally, providing solutions and support for issues related to our products or services.</li><li>Maintain a high level of product knowledge to offer accurate information to customers.</li><li>Keep detailed records of customer interactions, transactions, comments, and complaints.</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>Actualmente buscamos un Representante de Atención al Cliente entusiasta y orientado al cliente para unirse a nuestro equipo en crecimiento en el corazón de Londres, Reino Unido. Este puesto es crucial para garantizar la satisfacción y lealtad del cliente mediante un servicio excepcional a través de diversos canales como teléfono, correo electrónico y chat en vivo. Como primer punto de contacto, desempeñarás un papel clave en la representación de nuestra marca.</p><H3>Responsabilidades</h3><ul><li>Responder a las consultas de los clientes de forma rápida y profesional, ofreciendo soluciones para problemas relacionados con productos o servicios.</li><li>Mantener un alto nivel de conocimiento del producto para ofrecer información precisa.</li><li>Llevar registros detallados de las interacciones, transacciones, comentarios y quejas de los clientes.</li></ul>" + vacancy.Description;

            vacancy.Teams = ClientSupportCustomerService();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-8);
            vacancy.AdditionalText = beameryConvert;
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.CustomerSupport);
            vacancies.Add(vacancy);

            // 10. Project Manager
            jobTitle = new JobTitle("Project Manager", ["Basecamp", "Teamwork", "Planning and Organisation", "People management", "PMP / PRINCE II certification is a plus."]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "conv-projman12965";
            vacancy.Title_Es = "Gerente de Proyectos";
            vacancy.Locations = sanFranciscoLocation;
            vacancy.Description = "<p>We are a leading technology firm based in the heart of San Francisco, currently seeking an experienced and driven Project Manager to oversee and guide the development of innovative software solutions. This position is integral to our mission of delivering cutting-edge products that meet the evolving needs of our clients.</p><H3>Responsibilities</h3><ul><li>Lead the planning, execution, and delivery of software development projects, ensuring they are completed on time, within scope, and budget.</li><li>Collaborate with cross-functional teams, including software engineers, designers, and stakeholders, to define project objectives, scope, and deliverables.</li><li>Develop detailed project plans to track progress and adjust as necessary to meet changing needs and requirements.</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>Somos una empresa tecnológica líder con sede en el corazón de San Francisco, y buscamos un Gerente de Proyectos experimentado para supervisar el desarrollo de soluciones de software innovadoras. Este puesto es fundamental para nuestra misión de ofrecer productos de vanguardia.</p><H3>Responsabilidades</h3><ul><li>Liderar la planificación, ejecución y entrega de proyectos de desarrollo de software, asegurando que se completen a tiempo, dentro del alcance y del presupuesto.</li><li>Colaborar con equipos multifuncionales para definir objetivos, alcance y entregables del proyecto.</li><li>Desarrollar planes de proyecto detallados para realizar un seguimiento del progreso y realizar los ajustes necesarios.</li></ul>" + vacancy.Description;

            vacancy.Teams = ExecutiveManagementLeadership();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.Salary = new Salary
            {
                Currency = "USD",
                MinValue = 60000,
                MaxValue = 80000,
                Period = "yearly"
            };
            vacancy.AdditionalText = beameryConvert;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-9);
            vacancies.Add(vacancy);

            // 11. Medical Assistant
            jobTitle = new JobTitle("Medical Assistant", ["Certification from an accredited Medical Assistant Program", "CPR/BLS certification is preferred", "Strong understanding of medical terminology, procedures, and equipment."]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "conv-medassxa362";
            vacancy.Title_Es = "Asistente Médico";
            vacancy.Locations = chicagoLocation;
            vacancy.Description = "<p>We are a leading healthcare provider located in Edgewater, seeking a dedicated and compassionate Medical Assistant to join our team. This role is essential in facilitating patient care, providing support to our healthcare staff, and ensuring our clinic operates efficiently. The ideal candidate will have a patient-first attitude and a commitment to delivering high-quality healthcare services in Chicago.</p><H3>Responsibilities</h3><ul><li>Assist in the examination and treatment of patients under the direction of a physician.</li><li>Perform routine administrative tasks to support patient care, including scheduling appointments, maintaining medical records, and processing insurance information.</li><li>Conduct patient interviews, measure vital signs (i.e., pulse rate, temperature, blood pressure, weight, and height), and record information on patients' charts.</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>Somos un proveedor de atención médica líder ubicado en Edgewater, que busca un Asistente Médico dedicado y compasivo para unirse a nuestro equipo. Este rol es esencial para facilitar la atención al paciente y asegurar que nuestra clínica funcione de manera eficiente.</p><H3>Responsabilidades</h3><ul><li>Asistir en el examen y tratamiento de pacientes bajo la dirección de un médico.</li><li>Realizar tareas administrativas de rutina, como programar citas, mantener registros médicos y procesar información de seguros.</li><li>Realizar entrevistas a pacientes, medir signos vitales y registrar información en las historias clínicas.</li></ul>" + vacancy.Description;

            vacancy.Teams = OperationsClinical();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.AdditionalText = beameryConvert;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-10);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Healthcare);
            vacancies.Add(vacancy);

            // 12. Store Manager
            jobTitle = new JobTitle("Store Manager", ["Strong organizational and time-management abilities.", "Proven experience in a retail environment", "Knowledge of inventory stocking and control practices", "Ability to analyze sales data and market trends, and make data-driven decisions."]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "conv-storexyman362";
            vacancy.Title_Es = "Gerente de Tienda";
            vacancy.Locations = buffaloLocation;
            vacancy.Description = "<p>We are a premier retail establishment located in the vibrant community of Buffalo, New York, seeking a dynamic Store Manager to lead our team to success. This position is ideal for a results-driven individual with a passion for retail, exceptional leadership skills, and a commitment to delivering outstanding customer service.</p><H3>Responsibilities</h3><ul> <li>Oversee daily store operations, ensuring excellence in customer service and compliance with company policies and procedures.</li> <li>Develop and implement strategies to enhance sales, profitability, and store performance.</li> <li>Manage and motivate staff to achieve sales targets, while fostering a positive, collaborative work environment.</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>Somos un establecimiento minorista de primer nivel ubicado en Buffalo, Nueva York, que busca un Gerente de Tienda dinámico. Esta posición es ideal para una persona orientada a resultados con pasión por el comercio y habilidades de liderazgo excepcionales.</p><H3>Responsabilidades</h3><ul> <li>Supervisar las operaciones diarias de la tienda, garantizando la excelencia en el servicio al cliente y el cumplimiento de las políticas de la empresa.</li> <li>Desarrollar e implementar estrategias para mejorar las ventas y la rentabilidad.</li> <li>Gestionar y motivar al personal para alcanzar los objetivos de ventas.</li></ul>" + vacancy.Description;

            vacancy.Teams = ExecutiveManagementRetail();
            vacancy.WorkPattern = onSiteWorkPattern;
            vacancy.AdditionalText = beameryConvert;
            vacancy.CreateDate = DateTime.Now.AddMinutes(-11);
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Retail);
            vacancies.Add(vacancy);

            // 13. Software Engineer (Dansoft) Edited
            jobTitle = new JobTitle("Software Engineer (Dansoft) Edited", ["Strong organizational and time-management abilities.", "Proven experience in a retail environment", "Knowledge of inventory stocking and control practices", "Ability to analyze sales data and market trends, and make data-driven decisions."]);
            vacancy = RandomVacancyGenerator.GetRandomVacancy(rnd, jobTitle, noPrefix: true);
            vacancy.Id = "R-00462";
            vacancy.Title_Es = "Ingeniero de Software (Dansoft) Editado";
            vacancy.Locations = buffaloLocation;
            vacancy.Description = "<p>This job has been updated. Software Engineers complete several tasks during their workdays. Duties and responsibilities may vary depending on the employer or area of speciality. However, they typically include:</p><ul><li>Analysing client and user requirements</li><li>Writing code that creates new programs that satisfy requirements</li><li>Writing code that develops existing programs to add features or make them more efficient</li><li>Testing code and making adjustments until programs work reliably as required</li><li>Identifying and correcting program bugs</li><li>Writing technical specifications and instructions in collaboration with Technical Writers</li><li>Recommending new programs and technologies to clients and supervisors</li></ul>" + vacancy.Description;

            vacancy.Description_Es = "<p>Este trabajo ha sido actualizado. Los ingenieros de software realizan diversas tareas durante su jornada laboral. Las responsabilidades pueden variar, pero normalmente incluyen:</p><ul><li>Análisis de los requisitos de clientes y usuarios.</li><li>Escritura de código para crear nuevos programas que cumplan con los requisitos.</li><li>Desarrollo de programas existentes para añadir funciones o mejorar la eficiencia.</li><li>Prueba de código y realización de ajustes hasta que los programas funcionen de forma fiable.</li><li>Identificación y corrección de errores de programación (bugs).</li><li>Escritura de especificaciones técnicas en colaboración con redactores técnicos.</li><li>Recomendación de nuevos programas y tecnologías a clientes y supervisores.</li></ul>" + vacancy.Description;

            vacancy.Teams = ExecutiveManagementBackend();
            vacancy.WorkPattern = "REMOTE";
            vacancy.ApplicationUrl = "https://zktechnology-pt1.wd2.myworkdayjobs-impl.com/ZKTeco_External/job/London/Software-Engineer--Dansoft--Edited_R-00462/apply";
            vacancy.QuestionsRaw = MockScreeningQuestionGenerator.GenerateForDemo(MockScreeningQuestionGenerator.DemoKeys.Engineering);
            vacancy.CreateDate = DateTime.Now.AddMinutes(-12);
            vacancies.Add(vacancy);

            return vacancies;
        }
    }
}
