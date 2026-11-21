const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

console.log("Starting San3ty Viva Q&A PDF Generator...");

const sections = [
  {
    id: "sec1",
    title: "1. البيزنس وطريقة الشغل بالـ AI (Business & AI Workflow)",
    description: "أسئلة فهم نموذج العمل، القيمة المضافة لمنصة صنعتي، ودور الذكاء الاصطناعي في دورة حياة المشروع.",
    questions: [
      {
        num: 1,
        q: "اشرحلي المشروع في 30 ثانية من غير ولا كلمة تقنية: المشكلة إيه والحل إيه؟",
        proof: "docs/SRS.md",
        answer: `<strong>المشكلة:</strong> أي بيت بيحتاج صنايعي (سباك، كهربائي، نجار) بيواجه عشوائية وتأخير في المواعيد، قلق وخوف أمني من دخول شخص غريب البيت بدون معرفة هويته أو فيشه الجنائي، واستغلال مالي في الأسعار بدون أي ضمان رسمي بعد ما الفني يمشي.<br><br>
<strong>الحل:</strong> منصة <strong>"صنعتي" (San3ty)</strong> هي سوق إلكتروني موثوق يربط العميل بأقرب فني معتمد تم التحقق رسمياً من بطاقته وفيشه الجنائي، مع حجز ميعاد محدد بالساعة، وتسعيرة معاينة واضحة، وحظر طلب أي مصاريف إضافية إلا بموافقة كتابية من العميل عبر الأبلكيشن، وفاتورة رقمية معتمدة توفر فترة ضمان رسمي لأي صيانة.`
      },
      {
        num: 2,
        q: "مين الـ Actors في السيستم؟ وكل واحد مسموحله يعمل إيه؟",
        proof: "docs/SRS.md - Actors Specs",
        answer: `يوجد في منصة صنعتي 3 أدوار رئيسية (Roles) مع صلاحيات محددة تماماً:
<ul>
  <li><strong>Customer (العميل):</strong> يبحث عن الفنيين بالمنطقة والتخصص والتقييم، يحجز ميعاد متاح (مع حجز مؤقت 10 دقائق)، يوافق أو يرفض طلبات التكلفة الإضافية (Extra Costs)، يدفع الفاتورة، يقيّم الفني بنجوم ومراجعة، ويقدم شكوى أو طلب ضمان في حالة وجود عيب.</li>
  <li><strong>Technician (الفني / الصنايعي):</strong> يسجل حسابه ويرفع أوراق التوثيق (بطاقة، فيش جنائي، شهادات)، يدير جدول مواعيده وأوقات تفرغه (Slots)، يستقبل الحجوزات ويقبلها أو يرفضها، يطلب تكلفة إضافية أثناء الشغل بموافقة العميل، يصدر الفاتورة الرقمية، ويتابع رصيد أرباحه في محفظته ويطلب سحبها.</li>
  <li><strong>Admin (مدير المنصة):</strong> يراجع ويوثق أوراق الصنايعية (قبول/رفض بأسباب)، يفض الشكاوى والنزاعات بين العميل والفني، يوافق على طلبات سحب الأرباح، يدير نسبة عمولة المنصة (15%) ورسوم المعاينة، ويجمد الحسابات المخالفة.</li>
</ul>`
      },
      {
        num: 3,
        q: "وريني الـ SRS: فين الـ FR والـ BR والـ NFR؟",
        proof: "docs/SRS.md",
        answer: `ملف <code>docs/SRS.md</code> منظم بمعايير هندسة البرمجيات الدولية (IEEE 830):
<ul>
  <li><strong>الـ FR (Functional Requirements):</strong> مقسمة بالأقسام، مثل: <code>REQ-2.1</code> (البحث والتصفية بالمدينة والتخصص)، <code>REQ-3.1</code> (إنشاء الحجز)، <code>REQ-4.2</code> (طلب التكلفة الإضافية)، و <code>REQ-5.1</code> (إصدار الفاتورة الرقمية).</li>
  <li><strong>الـ BR (Business Rules):</strong> قواعد بيزنس صارمة، مثل: <code>BR-01</code> (قفل خانة الميعاد لمدة 10 دقائق لحين الدفع)، <code>BR-02</code> (حظر طلب أي تكلفة إضافية دون موافقة العميل كتابياً في التطبيق)، <code>BR-03</code> (خصم عمولة المنصة 15% من الفاتورة لحساب أرباح الفني)، و <code>BR-04</code> (تجميد الفني تلقائياً عند تسجيل 3 مخالفات).</li>
  <li><strong>الـ NFR (Non-Functional Requirements):</strong> معايير الجودة والأداء، مثل: <code>NFR-01</code> (زمن استجابة الصفحة أقل من ثانيتين)، <code>NFR-08</code> (تشفير كلمات المرور بـ PBKDF2 بـ 100 ألف دورة)، <code>NFR-11</code> (Role-Based Authorization)، و <code>NFR-13</code> (واجهة عربية أصيلة RTL وتصميم متجاوب مع الهواتف).</li>
</ul>`
      },
      {
        num: 4,
        q: "اختار Business Rule من الـ SRS، ووريني متطبقة فين في الكود.",
        proof: "src/San3ty.Infrastructure/Repositories/TechnicianRepository.cs (Lines 124-126)",
        answer: `<strong>القاعدة المختارة:</strong> لا يجوز إتاحة الفني للحجز أو ظهوره في نتائج البحث للعملاء إلا إذا كان حسابه نشطاً وموثقاً رسمياً من الإدارة:
<br><code>VerificationStatus == Verified && AccountStatus == Active</code><br><br>
<strong>مكان التطبيق في الكود:</strong>
<ol>
  <li>في الـ Domain Logic جوه <code>TechnicianRepository.cs</code>:
    <pre dir="ltr"><code>public bool IsEligibleForBooking(Technician technician) =>
    technician.AccountStatus == AccountStatus.Active &&
    technician.VerificationStatus == VerificationStatus.Verified;</code></pre>
  </li>
  <li>في استعلام الفلترة والبحث في <code>CustomerService.cs</code> (السطر 111):
    <pre dir="ltr"><code>.Where(t => t.VerificationStatus == VerificationStatus.Verified 
             && t.AccountStatus == AccountStatus.Active)</code></pre>
  </li>
</ol>`
      },
      {
        num: 5,
        q: "أنهي Feature السيستم مالوش لازمة من غيرها؟",
        proof: "San3ty Core Value Proposition",
        answer: `<strong>دورة الحجز المتكاملة والفاتورة الرقمية مع الضمان (End-to-End Booking Lifecycle & Digital Invoicing with Warranty)</strong>.<br><br>
<strong>السبب:</strong> لو المنصة مجرد بحث وأرقام تليفونات، هتبقى مجرد 'دليل أرقام أو جروب فيسبوك' ملوش أي عائد أو قيمة استثمارية. القيمة الحقيقية لمنصة صنعتي هي:
<ol>
  <li>حجز ميعاد محدد بالساعة ومنع تضارب المواعيد عبر الـ 10-minute Soft Lock.</li>
  <li>حماية العميل من استغلال الأسعار عبر حوكمة طلبات التكلفة الإضافية المسبقة.</li>
  <li>إصدار فاتورة رسمية تحمي حق العميل في فترة ضمان قانونية وتقتطع عمولة المنصة (15%).</li>
</ol>`
      },
      {
        num: 6,
        q: "إيه اللي يميز مشروعكم عن أي حل موجود؟ وريهولي شغال.",
        proof: "Features: Soft-Lock, Extra Cost Flow, AI Diagnostics",
        answer: `مشروعنا بيتميز بثلاث مزايا فريدة غير موجودة في السوق المحلي مجتمعة:
<ol>
  <li><strong>نظام حوكمة التكاليف الإضافية (Real-Time Extra Cost Governance):</strong> الصنايعي ميقدرش يفرض مليم زيادة إلا بطلب رسمي من داخل حسابه موضحاً السبب والسعر، ولا يبدأ الشغل إلا بموافقة العميل بضغطة زر.</li>
  <li><strong>قفل الميعاد المؤقت (10-Minute Slot Soft-Lock):</strong> حماية العميل من حجز شخص آخر لنفس الميعاد في لحظة الدفع.</li>
  <li><strong>مساعد التشخيص بالذكاء الاصطناعي (AI Diagnostics Assistant):</strong> العميل يقدر يرفع صورة العطل أو يدردش مع المساعد الذكي لتحديد نوع المشكلة والخدمة المطلوبة بدقة قبل الحجز.</li>
</ol>`
      },
      {
        num: 7,
        q: "قسمتوا الشغل إزاي؟ وريني الـ Features والـ Tasks والـ Cycles.",
        proof: "docs/WORK_ORDER.md",
        answer: `قسمنا الشغل في ملف <code>docs/WORK_ORDER.md</code> وفق منهجية معمارية صارمة:
<ul>
  <li><strong>Phases (المراحل الكبرى):</strong> 5 مراحل (Foundations, Admin Portal, Customer Flow, Secondary & AI, Architecture Modernization).</li>
  <li><strong>Features (الميزات):</strong> كل فيتشر تغطي قدرة متكاملة (مثل Feature 2.2: Technician Verification & Document Review).</li>
  <li><strong>Cycles (الدورات):</strong> كل Cycle تمثل شريحة عمودية كاملة (Vertical Slice) تنفذ عملية محددة من الـ ViewModel وحتى الـ Database، زي:
    <br><code>Cycle 2.2.2: Verify / Reject Technician (Edit Technician)</code></li>
  <li><strong>Tasks:</strong> مقسمة هندسياً بترتيب ثابت لا يتغير: <code>DAL &rarr; BLL &rarr; PL &rarr; Unit Test</code>.</li>
</ul>`
      },
      {
        num: 8,
        q: "وريني الـ Classes Specs اللي طلعت منها الـ Entities.",
        proof: "docs/CLASSES_SPECS.md & src/San3ty.Domain/Entities/",
        answer: `ملف <code>docs/CLASSES_SPECS.md</code> يحدد المواصفات المعمارية الدقيقة لكل الكيانات، ونوع كل Property، والعلاقات (1-to-many, 1-to-1)، والقيود.
<br>ومنها قمنا ببناء كلاسات الـ Domain في المجلد <code>src/San3ty.Domain/Entities/Models/</code>، مثل:
<code>Technician.cs</code>, <code>Customer.cs</code>, <code>Booking.cs</code>, <code>Invoice.cs</code>, <code>Complaint.cs</code>, <code>Wallet.cs</code>, و <code>Service.cs</code>.`
      },
      {
        num: 9,
        q: "وريني الـ Agent File: فيه إيه؟ وليه بنكتبه؟",
        proof: "docs/AGENT.md & AGENT.md",
        answer: `<strong>المكان:</strong> ملف <code>docs/AGENT.md</code> (وموجود أيضاً في جذر المشروع <code>AGENT.md</code>).<br><br>
<strong>محتواه:</strong> ملف تعليمات وقواعد هندسية صارمة للـ AI Agent، يحدد:
<ul>
  <li>الـ Tech Stack المستخدم (.NET 8, C# 12, EF Core, Tailwind CSS).</li>
  <li>قواعد الـ Clean Architecture الصارمة (Strict Inward Dependency).</li>
  <li>حظر تعديل قاعدة البيانات يدوياً بدون إذن، وحظر إنشاء مشاريع جديدة.</li>
  <li>الاعتماد على Repository Pattern والتخلص النهائي من كود الـ BL القديم.</li>
  <li>تطبيق FluentValidation للـ Server-side و DataAnnotations للـ Client-side.</li>
  <li>معايير التسمية الإلزامية للـ ViewModels باللاحقة <code>ViewModel</code> حصراً.</li>
</ul>
<strong>ليه بنكتبه؟</strong> علشان نلزم الـ AI بسياق موحد، ويمنع الـ Hallucination أو اقتراح حلول عشوائية تكسر معمارية المشروع عند بدء أي جلسة جديدة.`
      },
      {
        num: 10,
        q: "وريني الـ State File: آخر حاجة اتسجلت فيه إيه؟ وبتحدثه إمتى؟",
        proof: "docs/STATE.md",
        answer: `<strong>المكان:</strong> ملف <code>docs/STATE.md</code>.<br>
<strong>آخر ما تم تسجيله:</strong>
<ul>
  <li>اكتمال Phase 1 (Technician), Phase 2 (Admin Portal), Phase 3 (Customer), و Phase 4 (Reviews & AI).</li>
  <li>حذف كود الـ BL القديم وتطبيق الـ Repository Pattern كاملاً بـ 4 Repositories.</li>
  <li>تطبيق FluentValidation 11.9.0 على 19 ViewModel بالكامل.</li>
  <li>توحيد تسمية 69 كلاس ViewModel (تحويل اللاحقة من Vm إلى ViewModel في 119 ملف).</li>
  <li>نجاح كافة الـ Unit Tests الـ 26 بنسبة 100%.</li>
</ul>
<strong>متى يتم تحديثه؟</strong> بنحدثه فور الانتهاء من كل Feature أو Cycle لحفظ نقطة التقدم (Milestone) وتوفير الـ Context Tokens في الجلسات اللاحقة.`
      },
      {
        num: 11,
        q: "مين اللي بيخطط ومين اللي بينفذ في شغلك مع الـ AI؟ وليه بنفصلهم؟",
        proof: "Engineering Workflow Separation",
        answer: `<ul>
  <li><strong>المخطط (Architect / Planner):</strong> المطور البشري (الطالب/فريق العمل) باستخدام النماذج التفكيرية لتحليل المتطلبات (SRS) وتصميم العقود والـ Interfaces.</li>
  <li><strong>المنفذ (Coder / Builder):</strong> الـ AI لتوليد الكود وفقاً للتعليمات والمواصفات المحددة بدقة.</li>
  <li><strong>المراجع والـ Tech Lead:</strong> المطور البشري؛ هو من يراجع الكود، يختبر التغييرات، ويدير تشغيل الـ Unit Tests والـ Build.</li>
</ul>
<strong>ليه بنفصلهم؟</strong> لأن إعطاء الـ AI سلطة التخطيط والتنفيذ بدون رقابة يؤدي إلى Spaghetti Code وأخطاء تراكمية، بينما التخطيط المسبق يضمن أن الكود الناتج يتبع أفضل ممارسات هندسة البرمجيات.`
      },
      {
        num: 12,
        q: "اختار Cycle واحدة واحكيلي اتعملت إزاي، من أول ما طلبتها من الـ AI لحد ما راجعتها.",
        proof: "Cycle 2.2.2: Verify / Reject Technician Workflow",
        answer: `<strong>الدورة المختارة:</strong> <code>Cycle 2.2.2: Verify / Reject Technician</code>:
<ol>
  <li><strong>المطالبة:</strong> طلبنا إنشاء ميثود للأدمن لاعتماد أو رفض الفني، مع شرط إلزام الأدمن بكتابة سبب الرفض في حال الرفض.</li>
  <li><strong>التخطيط:</strong> حددنا الـ ViewModel وهو <code>VerifyTechnicianInputViewModel</code>، وصممنا العقد في <code>ITechnicianRepository</code>.</li>
  <li><strong>التنفيذ بالـ AI:</strong> تم إنشاء الـ Validator بقواعد شرطية (When IsApproved == false must have RejectionReason)، وكتابة ميثود التحقق في <code>TechnicianRepository</code>، وتوصيل الـ Action في <code>AdminController</code>.</li>
  <li><strong>المراجعة والاختبار:</strong> قمنا بتشغيل الـ Unit Tests للتأكد من رمي خطأ عند محاولة الرفض بدون سبب، والتأكد من تغير حالة الفني إلى <code>Verified</code> عند القبول مع الحفظ في قاعدة البيانات.`
      }
    ]
  },
  {
    id: "sec2",
    title: "2. EF Core والوصول للداتابيز (EF Core & Database Access)",
    description: "أسئلة تقنية حول Code First، الـ DbContext، إدارة الـ Repositories، استعلامات الـ Eager Loading، والـ Migrations.",
    questions: [
      {
        num: 13,
        q: "ربطت مشروعك بالداتابيز بأنهي طريقة؟",
        proof: "San3ty.Infrastructure Data Layer",
        answer: `باستخدام طريقة <strong>Code First</strong> عبر إطار العمل <strong>Entity Framework Core 8 (.NET 8)</strong>.<br>
كتبنا كلاسات الكيانات (Entities) بلغة C# أولاً في طبقة الـ Domain، ثم استخدمنا EF Core Migrations لتوليد جداول وقواعد البيانات تلقائياً على <strong>Microsoft SQL Server</strong>.`
      },
      {
        num: 14,
        q: "وريني الكلاس اللي بيربطك بالداتابيز.",
        proof: "src/San3ty.Infrastructure/Data/AppDbContext.cs",
        answer: `الكلاس هو <code>AppDbContext</code> الموجود في المسار:<br>
<code>src/San3ty.Infrastructure/Data/AppDbContext.cs</code><br><br>
يرث من <code>DbContext</code> ويحتوي على <code>DbSet&lt;T&gt;</code> لجميع جداول النظام:
<pre dir="ltr"><code>public DbSet&lt;User&gt; Users => Set&lt;User&gt;();
public DbSet&lt;Technician&gt; Technicians => Set&lt;Technician&gt;();
public DbSet&lt;Customer&gt; Customers => Set&lt;Customer&gt;();
public DbSet&lt;Admin&gt; Admins => Set&lt;Admin&gt;();
public DbSet&lt;Booking&gt; Bookings => Set&lt;Booking&gt;();
public DbSet&lt;Invoice&gt; Invoices => Set&lt;Invoice&gt;();
public DbSet&lt;Service&gt; Services => Set&lt;Service&gt;();
public DbSet&lt;Complaint&gt; Complaints => Set&lt;Complaint&gt;();
public DbSet&lt;Wallet&gt; Wallets => Set&lt;Wallet&gt;();</code></pre>`
      },
      {
        num: 15,
        q: "الـ Connection String فين؟ وليه مش Hard Coded؟",
        proof: "src/San3ty.Web/appsettings.json",
        answer: `موجودة داخل ملف الإعدادات <code>src/San3ty.Web/appsettings.json</code> تحت المفتاح <code>ConnectionStrings:DefaultConnection</code>.<br><br>
<strong>ليه مش Hard Coded؟</strong> لسببين جوهريين:
<ol>
  <li><strong>الأمان (Security):</strong> لمنع تسريب بيانات الاتصال الحساسة (كلمات المرور واسم السيرفر) في الـ Git Repository.</li>
  <li><strong>المرونة والـ CI/CD (Flexibility):</strong> إمكانية تغيير السيرفر بين بيئة التطوير (Development) وبيئة الإنتاج (Production) دون الحاجة لإعادة عمل Recompile للكود.`
      },
      {
        num: 16,
        q: "الـ DbContextOptions بتتبني فين وإزاي؟",
        proof: "src/San3ty.Web/Program.cs",
        answer: `بتتبني في ملف <code>Program.cs</code> عبر تفعيل مزود SQL Server وحقن الـ Connection String:
<pre dir="ltr"><code>builder.Services.AddDbContext&lt;AppDbContext&gt;(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));</code></pre>
والـ <code>AppDbContext</code> بيستقبل الـ <code>DbContextOptions&lt;AppDbContext&gt;</code> في الـ Constructor الخاص به ويمررها للكلاس الأب عبر <code>base(options)</code>.`
      },
      {
        num: 17,
        q: "عملت الـ Mapping بأنهي طريقة؟ وربهالي.",
        proof: "src/San3ty.Infrastructure/Data/Configurations/",
        answer: `باستخدام طريقة <strong>Fluent API</strong> عبر كلاسات إعداد منفصلة تطبق <code>IEntityTypeConfiguration&lt;T&gt;</code> لكل Entity في مجلد <code>Configurations/</code>.<br>
وفي ميثود <code>OnModelCreating</code> جوه <code>AppDbContext.cs</code> نقوم باستدعائها بمسح التجميعة تلقائياً:
<pre dir="ltr"><code>modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);</code></pre>
وهذا أفضل بكثير من كتابة الإعدادات داخل الـ DbContext مباشرة أو استخدام DataAnnotations على الموديلات.`
      },
      {
        num: 18,
        q: "الكويريز والعمليات بتكتبها فين؟",
        proof: "src/San3ty.Infrastructure/Repositories/",
        answer: `تُكتب حصرياً في طبقة الـ Repositories في مجلد:<br>
<code>src/San3ty.Infrastructure/Repositories/</code><br>
من خلال 4 مستودعات متخصصة:
<ul>
  <li><code>TechnicianRepository.cs</code>: كويريز الفنيين، أوراق التوثيق، والتصنيفات.</li>
  <li><code>BookingRepository.cs</code>: كويريز الحجوزات، المواعيد، والانتقال بين الحالات.</li>
  <li><code>InvoiceRepository.cs</code>: كويريز الفواتير، الحسابات المالية، والمحفظة.</li>
  <li><code>UserRepository.cs</code>: كويريز إدارة وتجميد المستخدمين وتحديد الرتب.</li>
</ul>`
      },
      {
        num: 19,
        q: "يعني إيه Repository، وليه استخدمته؟",
        proof: "Repository Pattern Design",
        answer: `<strong>معناه:</strong> هو Design Pattern يفصل طبقة الوصول للبيانات (Data Access Layer) عن طبقة منطق الأعمال (Business Logic Layer) ويعمل كـ In-memory Collection للموديلات.<br><br>
<strong>ليه استخدمناه؟</strong>
<ol>
  <li><strong>Separation of Concerns:</strong> الكنترولر والسيرفيس لا يعلمون تفاصيل EF Core أو SQL.</li>
  <li><strong>تسهيل الـ Unit Testing:</strong> نقدر نعمل Mock للـ <code>ITechnicianRepository</code> بسهولة لاختبار الكود دون الحاجة لداتابيز حقيقية.</li>
  <li><strong>مركزية الاستعلامات:</strong> أي تعديل في كويري معين يتم في مكان واحد فقط بدلاً من تعديله في عشرات الكنترولرز.`
      },
      {
        num: 20,
        q: "افتح أي Repository: إيه اللي المفروض يكون فيه؟",
        proof: "src/San3ty.Infrastructure/Repositories/TechnicianRepository.cs",
        answer: `نفتح <code>TechnicianRepository.cs</code>، ونجد فيه المكونات الأساسية القياسية:
<ol>
  <li><strong>Constructor Injection:</strong> حقن <code>AppDbContext</code>.</li>
  <li><strong>عمليات الـ CRUD الأساسية:</strong> <code>Add</code>, <code>Update</code>, <code>Delete</code>.</li>
  <li><strong>استعلامات مع الـ Eager Loading:</strong> ميثود <code>GetAllWithLoadingAsync</code> لجلب الكيانات المرتبطة مثل الخدمة والوثائق.</li>
  <li><strong>الفلترة والترتيب في الداتابيز:</strong> كود السيرش والسورت قبل <code>ToListAsync</code>.</li>
  <li><strong>Domain Aggregates:</strong> دوال حساب التقييم ومتطلبات الحظر وتوافق الشروط.`
      },
      {
        num: 21,
        q: "ليه الـ Repository بياخد الـ DbContext في الـ Constructor بدل ما يعمل new؟",
        proof: "Dependency Injection & Scoped Lifetime",
        answer: `لتطبيق مبدأ <strong>Inversion of Control (IoC)</strong> عبر <strong>Dependency Injection</strong>.<br>
الـ <code>DbContext</code> مسجل كـ <code>Scoped</code>، مما يضمن أن كل الـ Repositories في نفس الـ HTTP Request تتشارك نفس الاتصال ونفس الـ <strong>Change Tracker</strong> ونفس الـ Transaction، وعند انتهاء الطلب يتكفل إطار العمل بعمل <code>Dispose()</code> للاتصال تلقائياً.`
      },
      {
        num: 22,
        q: "إزاي عملت Inject للـ Repository جوه الـ Controller أو الـ Service؟",
        proof: "Program.cs & Service Constructors",
        answer: `خطوتين أساسيتين:
<ol>
  <li><strong>التسجيل في الـ DI في <code>Program.cs</code>:</strong>
    <pre dir="ltr"><code>builder.Services.AddScoped&lt;ITechnicianRepository, TechnicianRepository&gt;();</code></pre>
  </li>
  <li><strong>الاستقبال في الـ Constructor:</strong>
    <pre dir="ltr"><code>public class AdminService(ITechnicianRepository technicianRepository, ...) { ... }</code></pre>
  </li>
</ol>`
      },
      {
        num: 23,
        q: "وريني الـ Properties اللي بتمثل علاقة بين جدولين عندك.",
        proof: "src/San3ty.Domain/Entities/Models/Technician.cs & Booking.cs",
        answer: `في كلاس <code>Technician.cs</code> علاقة One-to-Many مع الخدمة والوثائق:
<pre dir="ltr"><code>// 1. Foreign Key صريح
public int? ServiceId { get; set; }

// 2. Reference Navigation Property (One)
public virtual Service? Service { get; set; }

// 3. Collection Navigation Property (Many)
public virtual ICollection&lt;TechnicianDocument&gt; Documents { get; set; } = [];</code></pre>
وفي كلاس <code>Booking.cs</code> علاقة One-to-One مع الفاتورة:
<pre dir="ltr"><code>public virtual Invoice? Invoice { get; set; }</code></pre>`
      },
      {
        num: 24,
        q: "افتح آخر Migration: فيها إيه، وبتقولك إيه عن الداتابيز؟",
        proof: "src/San3ty.Infrastructure/Data/Migrations/",
        answer: `ملف الـ Migration يحتوي على:
<ul>
  <li>ميثود <code>Up(MigrationBuilder migrationBuilder)</code>: التعليمات البرمجية لتطبيق التعديلات الجديدة على الداتابيز (مثل <code>CreateTable</code> أو <code>AddColumn</code> وتحديد الـ Foreign Keys والـ Indexes).</li>
  <li>ميثود <code>Down(MigrationBuilder migrationBuilder)</code>: الأوامر المعاكسة للتراجع عن هذا التعديل في حالة عمل Rollback.</li>
  <li>وبجانبها ملف <code>AppDbContextModelSnapshot.cs</code> الذي يمثل الحالة الكاملة الحالية لمخطط الجداول.`
      }
    ]
  },
  {
    id: "sec3",
    title: "3. الـ Request والـ MVC Life Cycle",
    description: "دورة معالجة الطلبات، Tag Helpers، الفاليديشن الهجين، الـ ViewModels، الـ Middlewares والـ Routing.",
    questions: [
      {
        num: 25,
        q: "وريني Request نوعه GET، هندلته إزاي؟",
        proof: "src/San3ty.Web/Controllers/AdminController.cs (Technicians Action)",
        answer: `في <code>AdminController.cs</code>: الأكشن <code>Technicians</code>:
<pre dir="ltr"><code>[HttpGet]
public async Task&lt;IActionResult&gt; Technicians(VerificationStatus? status, string? searchTerm, string? sortBy, bool isAscending = false)
{
    var vm = await technicianService.GetTechniciansListAsync(status, searchTerm, sortBy, isAscending);
    return View(vm);
}</code></pre>
يقوم باستقبال معايير الفلترة من الـ Query String، يستدعي السيرفيس، ويمرر الـ ViewModel المحمل بالبيانات للـ View للعرض.`
      },
      {
        num: 26,
        q: "وريني Request نوعه POST، هندلته إزاي؟",
        proof: "src/San3ty.Web/Controllers/AdminController.cs (VerifyTechnician Action)",
        answer: `في <code>AdminController.cs</code>:
<pre dir="ltr"><code>[HttpPost]
[ValidateAntiForgeryToken]
public async Task&lt;IActionResult&gt; VerifyTechnician(VerifyTechnicianInputViewModel input)
{
    var validationResult = await verifyTechnicianValidator.ValidateAsync(input);
    if (!validationResult.IsValid)
    {
        foreach (var error in validationResult.Errors)
            ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
    }

    if (!ModelState.IsValid)
        return View("ReviewTechnician", input);

    await technicianService.VerifyTechnicianAsync(input, adminId);
    TempData["SuccessMessage"] = "تم تحديث حالة الفني بنجاح";
    return RedirectToAction(nameof(Technicians));
}</code></pre>`
      },
      {
        num: 27,
        q: "ليه بنحط [HttpPost] فوق الـ Action؟",
        proof: "HTTP Verbs Restful Constraints",
        answer: `لضمان أن هذا الأكشن لا يستقبل إلا طلبات الـ HTTP POST فقط.<br>
هذا يمنع استدعاء عمليات التعديل أو الحذف عبر متصفح الويب من خلال رابط GET مباشر، ويحمي السيرفر من تغيير الحالة بطرق غير مشروعة، ويعيد المتصفح كود <code>405 Method Not Allowed</code> إذا حاول أحد طلب الرابط بـ GET.`
      },
      {
        num: 28,
        q: "ليه بنحط [ValidateAntiForgeryToken] فوق الـ Action؟",
        proof: "CSRF Security Protection",
        answer: `للحماية من هجمات <strong>Cross-Site Request Forgery (CSRF)</strong>.<br>
تقوم بالتحقق من أن الطلب الوارد يحتوي على رمز أمان (Token) صالح تم توليده من نموذج حقيقي داخل موقعنا ومطابق للـ Cookie المشفرة للمستخدم، مما يمنع المواقع الخبيثة من استغلال جلسة المستخدم لتنفيذ عمليات بالنيابة عنه.`
      },
      {
        num: 29,
        q: "الداتا اللي في الفورم وصلت للـ Action إزاي؟ والـ attribute name لازم يبقى إيه؟",
        proof: "ASP.NET Core Model Binding Mechanism",
        answer: `وصلت عبر ميزة <strong>Model Binding</strong> في ASP.NET Core، والتي تقوم بقراءة البيانات من <code>Request.Form</code> ومطابقتها مع خواص كائن الـ ViewModel.<br>
يجب أن تكون قيمة الـ <code>name</code> attribute في حقل الـ HTML مطابقة تماماً لاسم الـ Property في كلاس الـ ViewModel (مثلاً <code>name=\"RejectionReason\"</code>). والـ Tag Helper <code>asp-for</code> يقوم بتوليد ذلك تلقائياً.`
      },
      {
        num: 30,
        q: "وريني الـ Validation في الـ POST Action: عملته بإيه؟",
        proof: "FluentValidation 11.9.0 & DataAnnotations Hybrid Setup",
        answer: `عملناه بالنهج الهجين الأكثر احترافية (Hybrid Validation):
<ol>
  <li><strong>Client-Side:</strong> تركنا DataAnnotations الأساسية (Required, StringLength) على الـ ViewModels لتوليد سمات <code>data-val-*</code> للتحقق الفوري في المتصفح.</li>
  <li><strong>Server-Side:</strong> قمنا ببناء 19 كلاس <strong>FluentValidation</strong> (يرث من <code>AbstractValidator&lt;T&gt;</code>) للتحقق من الشروط المعقدة وقواعد البيزنس، ونقوم بفحصها يدparam داخل الـ POST Action وحقن الأخطاء في <code>ModelState.AddModelError</code>.</li>
</ol>`
      },
      {
        num: 31,
        q: "بتبعت الداتا بين الـ Action والـ View بالـ Domain Model ولا بحاجة تانية؟ يعني إيه ViewModel أو DTO؟",
        proof: "San3ty.Application.ViewModels",
        answer: `نبعتها حصرياً بالـ <strong>ViewModels</strong> ولا نمرر الـ Domain Models للـ Views إطلاقاً.<br><br>
<strong>الـ ViewModel / DTO:</strong> هو كائن نقل بيانات مخصص لواجهة العرض فقط:
<ul>
  <li>لا يحتوي على كود أو اتصالات بقاعدة البيانات.</li>
  <li>يحتوي فقط على الحقول المطلوبة في الشاشة مما يمنع ثغرات الـ <strong>Over-Posting / Mass Assignment</strong>.</li>
  <li>يمنع تسريب البيانات الحساسة ككلمات المرور المشفرة أو أرقام الهوية.</li>
</ul>`
      },
      {
        num: 32,
        q: "وريني الـ Mapping بين الـ Domain Model والـ ViewModel.",
        proof: "src/San3ty.Application/Mapping/",
        answer: `باستخدام مكتبة <strong>AutoMapper</strong> عبر Profiles منظمة في مجلد <code>Mapping/</code>:<br>
<code>AdminMappingProfile.cs</code>, <code>CustomerMappingProfile.cs</code>, و <code>TechnicianMappingProfile.cs</code>.<br>
مثال:
<pre dir="ltr"><code>CreateMap&lt;Technician, AdminTechnicianItemViewModel&gt;()
    .ForMember(dest => dest.ServiceName, opt => opt.MapFrom(src => src.Service != null ? src.Service.NameAr : "غير محدد"))
    .ForMember(dest => dest.CompletedBookingsCount, opt => opt.MapFrom(src => src.Bookings.Count(b => b.Status == BookingStatus.Completed)));</code></pre>`
      },
      {
        num: 33,
        q: "وريني الـ Cycle بتاعة الـ Add أو الـ Update.",
        proof: "Standard MVC End-to-End Cycle",
        answer: `<ul>
  <li><strong>في الـ Add:</strong>
    GET Action يفتح الفورم فارغة &rarr; المستخدم يملأ البيانات &rarr; POST Action يستقبل الـ ViewModel &rarr; التحقق بالـ FluentValidation &rarr; التحويل للـ Entity والحفظ عبر الـ Repository &rarr; التوجيه بـ <code>RedirectToAction</code>.</li>
  <li><strong>في الـ Update:</strong>
    GET Action يستقبل الـ ID ويجلب الكائن القديم من الـ Repository ويعرضه في الفورم &rarr; POST Action يستقبل البيانات المعدلة مع الـ ID المخفي &rarr; التحقق &rarr; تعديل الكائن القديم وحفظ التغييرات &rarr; <code>RedirectToAction</code>.</li>
</ul>`
      },
      {
        num: 34,
        q: "عملت الـ Update إزاي: بتعدل القيم بإيدك على الكائن القديم، ولا بـ Update()؟",
        proof: "Selective Update vs context.Update",
        answer: `في التطبيقات الإنتاجية والآمنة نعتمد على <strong>تعديل القيم المسموح بها يدوياً على الكائن القديم (Selective Update)</strong> بعد جلبه من الـ Repository لضمان عدم التلاعب بالحقول الحساسة (مثل الرصيد أو كلمة المرور).<br>
وفي الـ Repositories نستخدم أيضاً <code>context.Update(entity)</code> عند استبدال كيان بالكامل وتعديل حالته إلى <code>EntityState.Modified</code>.`
      },
      {
        num: 35,
        q: "رسالة 'تم الحفظ' بتظهر بعد الـ Redirect إزاي؟",
        proof: "TempData Lifecycle",
        answer: `باستخدام <code>TempData[\"SuccessMessage\"] = \"تم الحفظ بنجاح\";</code>.<br>
السبب: أن <code>TempData</code> تعتمد داخلياً على الـ Cookie أو الـ Session وتبقى صالحة لطلب HTTP إضافي واحد حتى يكتمل الـ Redirect إلى الصفحة الجديدة، بينما الـ <code>ViewBag</code> تنتهي وتفقد قيمتها فور حدوث الـ Redirect لأن المتصفح ينشئ Request جديد بالكامل.`
      },
      {
        num: 36,
        q: "وريني الـ Client-side Validation، عملته إزاي؟",
        proof: "Views/Shared/_ValidationScriptsPartial.cshtml",
        answer: `عبر استخدام الـ Tag Helpers مع مكتبات التحقق:
<ol>
  <li>الخاصية <code>asp-for</code> على حقل الإدخال تولد سمات HTML5 القياسية (<code>data-val=\"true\"</code>, <code>data-val-required</code>).</li>
  <li>في أسفل الـ View نستدعي مكتبات التحقق:
    <pre dir="ltr"><code>@section Scripts {
    &lt;partial name=\"_ValidationScriptsPartial\" /&gt;
}</code></pre>
    والتي تضم بالترتيب: <code>jquery.js</code> &larr; <code>jquery.validate.js</code> &larr; <code>jquery.validate.unobtrusive.js</code>.</li>
</ol>`
      },
      {
        num: 37,
        q: "افتح Query فيها Include: احتاجتها ليه؟ ومن غيرها EF بيجيب الـ Related Entities لوحده؟",
        proof: "src/San3ty.Infrastructure/Repositories/TechnicianRepository.cs (Line 74)",
        answer: `في <code>TechnicianRepository.cs</code>:
<pre dir="ltr"><code>context.Technicians
    .Include(t => t.Service)
    .Include(t => t.Documents)
    .Include(t => t.Reviews)</code></pre>
<strong>احتاجناها ليه؟</strong> لتطبيق الـ <strong>Eager Loading</strong> وجلب بيانات الخدمة والوثائق في نفس استعلام الـ SQL (JOIN).<br>
<strong>من غيرها؟</strong> لا، EF Core لا يقوم بتحميل الكيانات المرتبطة تلقائياً لحماية الأداء، وستكون قيمة <code>t.Service</code> فارغة (<code>null</code>).`
      },
      {
        num: 38,
        q: "الـ Method اللي بتجيب منها الداتا للـ Pagination بترجع IQueryable ولا IEnumerable؟ ولو كانت بترجع IEnumerable، الـ Skip والـ Take هيتنفذوا فين؟",
        proof: "Database-level Query Execution",
        answer: `بترجع <code>IQueryable</code> لضمان ترجمة ميثودز <code>Skip</code> و <code>Take</code> إلى أوامر SQL على السيرفر:
<pre dir="ltr"><code>OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY</code></pre>
لو كانت بترجع <code>IEnumerable</code>، فسيتم جلب كل جدول البيانات بالكامل من السيرفر وتحميل آلاف السجلات في ذاكرة الـ RAM أولاً، ثم يتم تطبيق <code>Skip</code> و <code>Take</code> في الذاكرة، وهو ما يسبب بطئاً شديداً وانهياراً للسيرفر.`
      },
      {
        num: 39,
        q: "إمتى ممكن تحتاج AsEnumerable؟ وبتحطها فين في الـ Query؟",
        proof: "Client vs Server Evaluation",
        answer: `نحتاجها إذا أردنا استدعاء دالة بلغة C# مخصصة لا يستطيع EF Core ترجمتها إلى SQL (مثل تنسيق نصي معقد أو تشفير).<br>
<strong>مكان وضعها:</strong> تُوضع في <strong>نهاية الـ Query</strong> بعد تطبيق كافة فلاتر الـ <code>Where</code> والـ <code>Skip/Take</code>، لضمان أن ما ينتقل لذاكرة التطبيق هو فقط السجلات المستهدفة للصفحة الحالية.`
      },
      {
        num: 40,
        q: "وريني الـ Pagination: عملته بأنهي Methods؟ وليه؟",
        proof: "Pagination Implementation",
        answer: `باستخدام:
<pre dir="ltr"><code>query.OrderBy(x => x.CreatedAt)
     .Skip((pageNumber - 1) * pageSize)
     .Take(pageSize)
     .ToListAsync();</code></pre>
<strong>وليه؟</strong> لأن <code>OrderBy</code> إلزامي في SQL Server لضمان ثبات الترتيب عند تصفح الصفحات، و <code>Skip</code> تتجاوز سجلات الصفحات السابقة، و <code>Take</code> تجلب حجم الصفحة المطلوبة فقط.`
      },
      {
        num: 41,
        q: "يعني إيه Middleware؟ وريني اللي في Program.cs وكل واحدة بتعمل إيه.",
        proof: "src/San3ty.Web/Program.cs Pipeline",
        answer: `<strong>معناه:</strong> هو مكون برمجي في الـ Request Pipeline يستقبل الطلب الوارد، ينفذ مهمة محددة، ثم يمرره للـ Middleware التالي أو ينهي الطلب.<br>
في <code>Program.cs</code> مرتبة كالآتي:
<ul>
  <li><code>UseExceptionHandler</code>: التقاط الأخطاء وعرض صفحة خطأ مخصصة.</li>
  <li><code>UseStaticFiles</code>: تقديم ملفات الـ CSS, JS والصور من مجلد <code>wwwroot</code>.</li>
  <li><code>UseRouting</code>: مطابقة مسار الـ URL مع الـ Endpoints.</li>
  <li><code>UseAuthentication</code>: التحقق من هوية صاحب الطلب (Cookie/Identity).</li>
  <li><code>UseAuthorization</code>: التحقق من صلاحيات ورتبة المستخدم (Admin/Technician/Customer).</li>
  <li><code>MapControllerRoute</code>: ربط الطلب بالكنترولر والأكشن المناسبين.</li>
</ul>`
      },
      {
        num: 42,
        q: "ليه ترتيب الـ Middlewares مهم؟",
        proof: "ASP.NET Core Pipeline Architecture",
        answer: `لأن الـ Pipeline يعمل بتسلسل منطقي أحادي الاتجاه ذهاباً وإياباً:
<ol>
  <li>معالج الأخطاء في الأول ليمسك أي خطأ يحدث في المراحل التالية.</li>
  <li>الـ Routing يجب أن يسبق الـ Authorization ليعرف السيرفر إلى أي صفحة يتجه الطلب.</li>
  <li>الـ Authentication يجب أن تسبق الـ Authorization لأننا نحتاج لمعرفة 'من أنت؟' أولاً قبل أن نقرر 'هل مسموح لك بالدخول أم لا؟'.</li>
</ol>`
      },
      {
        num: 43,
        q: "وريني الـ Routing: الـ URL ده بيوصل لأنهي Controller وأنهي Action؟",
        proof: "Default Conventional Route Pattern",
        answer: `النمط المسجل في <code>Program.cs</code> هو:
<pre dir="ltr"><code>pattern: \"{controller=Customer}/{action=Index}/{id?}\"</code></pre>
فلو طلب المستخدم: <code>/Admin/Technicians/10</code>:
<ul>
  <li>الجزء الأول: <code>Controller = Admin</code>.</li>
  <li>الجزء الثاني: <code>Action = Technicians</code>.</li>
  <li>الجزء الثالث: <code>id = 10</code>.</li>
</ul>`
      },
      {
        num: 44,
        q: "يعني إيه {id?}؟ وإيه صفحة البداية في مشروعك؟",
        proof: "Route Optional Parameters & Landing Page",
        answer: `علامة الاستفهام <code>?</code> تعني أن الباراميتر <code>id</code> اختياري (Optional)، فلو لم يتم تمريره في الرابط سيعمل الأكشن وتكون قيمته <code>null</code>.<br>
<strong>صفحة البداية في مشروعنا:</strong> هي صفحة استكشاف خدمات وبحث الفنيين في بوابة العميل <code>Customer/Index</code> أو صفحة الهبوط الرئيسية.`
      }
    ]
  },
  {
    id: "sec4",
    title: "4. جودة الكود متقدم سيكا (Advanced Code Quality)",
    description: "الأمان، مقاومة الهجمات، أداء الـ AsNoTracking، التحكم في التزامن (Concurrency)، والـ Asynchronous Programming.",
    questions: [
      {
        num: 45,
        q: "لو الـ SQL Server مقفول وفتحت الموقع، اليوزر هيشوف إيه؟ جرب قدامي.",
        proof: "Custom Error Handling in Program.cs",
        answer: `المستخدم لن يرى شاشة صفراء أو الـ Stack Trace الكاشفة لتفاصيل السيرفر إطلاقاً.<br>
سيرى <strong>صفحة خطأ ودية ومخصصة (Friendly 500 Error Page)</strong> توضح حدوث عطل مؤقت في الخدمة، بفضل تفعيل <code>app.UseExceptionHandler(\"/Home/Error\")</code> الذي يحجب التفاصيل التقنية في بيئة الإنتاج لحماية أمن النظام.`
      },
      {
        num: 46,
        q: "ليه الـ Actions بتاعتك async؟ وإيه الفرق لو شلنا await؟",
        proof: "Async/Await Scalability in ASP.NET Core",
        answer: `لأن استعلامات قاعدة البيانات هي عمليات <strong>I/O Bound</strong>.<br>
استخدام <code>async/await</code> يحرر الـ Thread الخاص بالسيرفر ليعود لـ ThreadPool ويخدم مستخدمين آخرين أثناء انتظار رد الداتابيز، مما يرفع قدرة استيعاب السيرفر (High Scalability and Throughput).<br>
لو شلنا <code>await</code>، سينتظر الـ Thread مجمداً (Blocking) مما يستنزف الـ Threads ويوقف السيرفر عند زيادة الزوار.`
      },
      {
        num: 47,
        q: "افتح الـ Profiler أو الـ Logs: كام Query بتتنفذ لما صفحة القائمة تفتح؟",
        proof: "SQL Query Inspection via Eager Loading",
        answer: `استعلام SQL واحد أو اثنان فقط بفضل استخدام الـ Eager Loading عبر <code>Include</code> في الـ Repositories.<br>
لا توجد استعلامات متكررة في حلقات مفرغة (No N+1 Query Problem)، حيث يتم سحب بيانات الفنيين مع خدماتهم ووثائقهم دفعة واحدة في استعلام مجمّع عالي الأداء.`
      },
      {
        num: 48,
        q: "مين بيقفل الاتصال بالداتابيز في مشروعك؟",
        proof: "DI Container Scope Disposal",
        answer: `الـ <strong>Dependency Injection Container</strong> الخاص بـ ASP.NET Core هو المسؤول عن قفل الاتصال.<br>
لأن الـ <code>DbContext</code> مسجل بدورة حياة <code>Scoped</code>، فعند انتهاء دورة الـ HTTP Request بالكامل، يقوم الـ Container تلقائياً باستدعاء دالة <code>Dispose()</code> لتحرير الاتصال وإعادته للـ Connection Pool.`
      },
      {
        num: 49,
        q: "الـ Connection String والـ Secrets اترفعوا على GitHub؟ وريني .gitignore.",
        proof: ".gitignore file",
        answer: `لا، البيانات الحساسة محمية ومفصولة تماماً.<br>
ملف <code>.gitignore</code> يستثني ملفات البيئة والإعدادات الحساسة وملفات الـ Build (مثل <code>bin/</code>, <code>obj/</code>, <code>.vs/</code>)، وفي الإنتاج يتم الاعتماد على <strong>Environment Variables</strong> أو <strong>Azure Key Vault</strong> بدلاً من حفظها في الكود المصدر.`
      },
      {
        num: 50,
        q: "لو حد كتب ' OR 1=1 -- في البحث، أو <script> في الاسم، إيه اللي هيحصل؟ وليه؟",
        proof: "SQL Injection & XSS Protection",
        answer: `<ul>
  <li><strong>لو كتب ' OR 1=1 -- :</strong> لن يحدث أي اختراق لقاعدة البيانات، لأن Entity Framework Core يتعامل مع كل المدخلات كـ <strong>Parameterized Queries</strong>، فيبحث عن الجملة كنص عادي داخل حقل الاسم.</li>
  <li><strong>لو كتب &lt;script&gt; :</strong> محرك Razor يقوم بعمل <strong>HTML Encoding</strong> تلقائي لكل القيم المعروضة عبر <code>@Model.Name</code> ويحول الرموز إلى <code>&amp;lt;script&amp;gt;</code> فلا يمكن للمتصفح تنفيذها ككود جافاسكريبت، مما يحمي النظام من هجمات XSS.</li>
</ul>`
      },
      {
        num: 51,
        q: "افتح الـ HTML المتولد لأي فورم ووريني الـ AntiForgery Token.",
        proof: "Form Tag Helper Generated Output",
        answer: `عند فحص الـ HTML لأي فورم POST نجد حقلاً مخفياً يتم توليده تلقائياً بواسطة الـ Form Tag Helper:
<pre dir="ltr"><code>&lt;input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"CfDJ8N...\" /&gt;</code></pre>
يقوم السيرفر بمطابقته مع الـ Cookie المشفرة للمتصفح للتحقق من هوية الفورم وحماية المستخدم من هجمات الـ CSRF.`
      },
      {
        num: 52,
        q: "لو اتنين حجزوا آخر قطعة (أو سلوت) في نفس اللحظة، المشروع هيعمل إيه؟",
        proof: "10-Minute Slot Soft-Lock & Concurrency Strategy",
        answer: `المشروع مجهز بحماية <strong>10-Minute Soft-Lock</strong> على مستوى الـ <code>AvailabilitySlot</code>:<br>
أول عميل يضغط على حجز السلوت، يتم تحديث الحقل <code>IsLocked = true</code> وتسجيل توقيت القفل <code>LockedUntil = DateTime.UtcNow.AddMinutes(10)</code>.<br>
العميل الثاني في نفس اللحظة سيفشل طلبه لأن الاستعلام يفحص <code>!s.IsLocked</code>، وستظهر له رسالة ودية: 'هذا الميعاد محجوز حالياً أو قيد استكمال الحجز من عميل آخر'.`
      },
      {
        num: 53,
        q: "يعني إيه Refactoring؟ وإيه معايير الجودة الأربعة؟",
        proof: "Code Refactoring Principles",
        answer: `<strong>الـ Refactoring:</strong> هو تحسين وتعديل البنية الداخلية للكود وتنظيفه دون تغيير سلوكه أو وظائفه الخارجية للمستخدم.<br><br>
<strong>معايير الجودة الأربعة:</strong>
<ol>
  <li><strong>Maintainability:</strong> سهولة صيانة الكود وإضافة ميزات جديدة مستقبلاً.</li>
  <li><strong>Readability:</strong> وضوح التسميات واتباع المعايير الهندسية القياسية.</li>
  <li><strong>Testability:</strong> قابلية الكود للاختبار الآلي عبر الـ Unit Tests.</li>
  <li><strong>Scalability:</strong> قدرة التطبيق على تحمل زيادة الأحمال والمستخدمين دون انهيار.</li>
</ol>`
      },
      {
        num: 54,
        q: "استخدمت AsNoTracking فين؟ وليه هنا بالذات؟",
        proof: "src/San3ty.Infrastructure/Repositories/TechnicianRepository.cs",
        answer: `استخدمناها في جميع استعلامات القراءة فقط (Read-Only Queries) في الـ Repositories، مثل البحث وتفاصيل الفني وقوائم الحجوزات.<br><br>
<strong>ليه هنا بالذات؟</strong> لأن البيانات معروضة للقراءة فقط ولن نقوم بعمل <code>SaveChanges()</code> عليها، وإيقاف الـ <strong>Change Tracker</strong> يوفر أكثر من 40% من استهلاك الـ RAM ويسرع زمن تنفيذ الكويري بشكل ملحوظ.`
      },
      {
        num: 55,
        q: "الـ Navigation Property اللي بتمثل الـ Many عندك نوعها إيه: ICollection ولا List ولا IEnumerable؟ ولو غيرتها لـ IEnumerable، إيه اللي مش هتقدر تعمله؟",
        proof: "Navigation Properties Abstraction",
        answer: `نوعها <strong><code>ICollection&lt;T&gt;</code></strong> (مثل <code>ICollection&lt;Booking&gt; Bookings</code>).<br><br>
<strong>لو غيرناها لـ IEnumerable:</strong>
لن نتمكن من استخدام ميثودز الإضافة والحذف والتعديل مثل <code>.Add()</code> و <code>.Remove()</code> و <code>.Clear()</code>، لأن <code>IEnumerable</code> هي واجهة مخصصة للقراءة والتكرار فقط (Iteration Only). ونفضل <code>ICollection</code> على <code>List</code> لأنها تحقق مبدأ التجريد (Abstraction).`
      }
    ]
  },
  {
    id: "sec5",
    title: "5. الـ Architecture والـ Dependency Injection",
    description: "مبادئ الـ Clean Architecture، اتجاه الـ References، أنواع الـ Lifetimes، ومطابقة الواجهات بالـ DI Container.",
    questions: [
      {
        num: 56,
        q: "وريني الـ Layers اللي في الـ Solution. كل Layer مسئولة عن إيه؟",
        proof: "Solution Explorer Projects",
        answer: `المشروع مبني وفق معمارية <strong>Clean Architecture</strong> بـ 5 مشاريع منفصلة:
<ol>
  <li><code>San3ty.Domain</code>: قلب النظام (Core)، يحتوي على الـ Entities، الـ Enums، وخالي من أي مكتبات خارجية.</li>
  <li><code>San3ty.Application</code>: منطق الأعمال، يحتوي على الـ Interfaces، الـ ViewModels، الـ Validators، والـ AutoMapper Profiles.</li>
  <li><code>San3ty.Infrastructure</code>: التعامل مع العالم الخارجي؛ يحتوي على <code>AppDbContext</code>، الـ Repositories، والـ Migrations.</li>
  <li><code>San3ty.Web</code>: واجهة المستخدم والكنترولرز (Controllers, Views, Tailwind UI).</li>
  <li><code>San3ty.Application.UnitTests</code>: مشروع الاختبارات الآلية (26 اختبار بنجاح 100%).</li>
</ol>`
      },
      {
        num: 57,
        q: "مين عامل Reference لمين؟ وليه الاتجاه ده؟",
        proof: "Strict Inward Dependency Rule",
        answer: `الاتجاه صارم من الخارج إلى الداخل (Inward):
<ul>
  <li><code>Domain</code>: لا يعتمد على أي مشروع آخر.</li>
  <li><code>Application</code>: يعتمد على <code>Domain</code> فقط.</li>
  <li><code>Infrastructure</code>: يعتمد على <code>Application</code> و <code>Domain</code>.</li>
  <li><code>Web</code>: يعتمد على <code>Infrastructure</code> و <code>Application</code>.</li>
</ul>
<strong>ليه الاتجاه ده؟</strong> لضمان استقلالية قواعد العمل (Business Logic) تماماً عن أي قاعدة بيانات أو إطار عمل واجهة مستخدم.`
      },
      {
        num: 58,
        q: "الـ Controller بيكلم الـ DbContext على طول؟ ولو لأ، بيكلم مين؟",
        proof: "Loose Coupling via Controller Dependencies",
        answer: `لا، الكنترولر لا يكلم الـ <code>DbContext</code> نهائياً.<br>
الكنترولر يتواصل فقط مع <strong>الـ Services أو الـ Repositories عبر الـ Interfaces</strong> المحقونة في الـ Constructor (مثل <code>ITechnicianService</code> أو <code>ITechnicianRepository</code>) لتحقيق الـ Loose Coupling وفصل المسؤوليات.`
      },
      {
        num: 59,
        q: "عندك Service Layer؟ إيه الفرق بينها وبين الـ Repository؟",
        proof: "Services vs Repositories Roles",
        answer: `نعم، لدينا طبقة خدمات متكاملة (<code>AdminService</code>, <code>CustomerService</code>, <code>TechnicianService</code>).<br><br>
<strong>الفرق الجوهري:</strong>
<ul>
  <li><strong>الـ Repository:</strong> مسؤول فقط عن التعامل مع البيانات (Data Access) وتنفيذ الكويريز وعمليات الـ CRUD.</li>
  <li><strong>الـ Service:</strong> تحتوي على منطق العمل (Business Rules)، وتنسق بين أكثر من Repository، وتجري عمليات التحويل والـ Mapping، وتدير إرسال الإشعارات والعمليات المركبة.</li>
</ul>`
      },
      {
        num: 60,
        q: "الـ Business Rule مكانها في أنهي Layer؟ وليه؟",
        proof: "Domain & Application Layers",
        answer: `مكانها في طبقة الـ <strong>Application أو الـ Domain</strong>، وليس في الكنترولر أو الـ View.<br><br>
<strong>السبب:</strong> لضمان تطبيق نفس القواعد بغض النظر عن مصدر الطلب (سواء كان من متصفح Web MVC، أو تطبيق Mobile عبر API، أو اختبارات Unit Tests)، ولمنع تكرار الكود وتسهيل صيانته.`
      },
      {
        num: 61,
        q: "الـ Entities والـ ViewModels موجودين في أنهي Layer؟",
        proof: "Project Structure",
        answer: `<ul>
  <li>الـ <strong>Entities</strong>: موجودة في طبقة الـ <code>San3ty.Domain/Entities/Models/</code> لأنها تمثل جوهر النظام وبيانات الجداول.</li>
  <li>الـ <strong>ViewModels</strong>: موجودة في طبقة الـ <code>San3ty.Application/ViewModels/</code> لأنها تمثل عقود نقل البيانات وتخدم متطلبات الشاشات المختلفة.</li>
</ul>`
      },
      {
        num: 62,
        q: "لو هنغير SQL Server بـ PostgreSQL، هتعدل في أنهي ملفات؟",
        proof: "Database Agnostic Architecture",
        answer: `سنعدل فقط في ملفين داخل طبقة الـ <code>San3ty.Infrastructure</code> و <code>San3ty.Web</code>:
<ol>
  <li>تثبيت حزمة <code>Npgsql.EntityFrameworkCore.PostgreSQL</code>.</li>
  <li>تغيير سطر الإعداد في <code>Program.cs</code> من <code>options.UseSqlServer(...)</code> إلى <code>options.UseNpgsql(...)</code> وتعديل الـ Connection String.</li>
  <li>إنشاء Migration جديدة متوافقة مع PostgreSQL.</li>
</ol>
ولن نلمس سطراً واحداً في كود الـ Domain أو الـ Application أو الـ Controllers.`
      },
      {
        num: 63,
        q: "لو هنعمل Mobile App بنفس الـ Business، إيه اللي هنعيد استخدامه وإيه اللي هنكتبه من جديد؟",
        proof: "Reusability in Clean Architecture",
        answer: `<ul>
  <li><strong>سنعيد استخدام 100%</strong> من مشاريع <code>Domain</code> و <code>Application</code> و <code>Infrastructure</code> بكافة قواعد العمل والـ Repositories والـ Validations والـ Mapping.</li>
  <li><strong>سنكتب فقط:</strong> واجهات API Controllers ترجع بيانات بتنسيق JSON بدلاً من الـ MVC Views التي ترجع HTML.</li>
</ul>`
      },
      {
        num: 64,
        q: "يعني إيه Dependency Injection؟ وإيه علاقته بالـ IoC؟",
        proof: "IoC & DI Concepts",
        answer: `<ul>
  <li><strong>Inversion of Control (IoC):</strong> هو المبدأ العام الذي ينص على سحب مسؤولية إنشاء وإدارة دورة حياة الكائنات من المطور وإسنادها لإطار عمل خارجي.</li>
  <li><strong>Dependency Injection (DI):</strong> هو النمط البرمجي والتطبيق العملي لمبدأ IoC، حيث يقوم إطار العمل بتمرير (حقن) الكائنات المطلوبة عبر الـ Constructor للكلاس الذي يحتاجها.</li>
</ul>`
      },
      {
        num: 65,
        q: "وريني الـ Services المتسجلة في Program.cs. كل سطر بيسجل إيه؟",
        proof: "src/San3ty.Web/Program.cs (DI Registrations)",
        answer: `في <code>Program.cs</code> مسجل الآتي:
<pre dir="ltr"><code>// 1. قاعدة البيانات والـ DbContext
builder.Services.AddDbContext&lt;AppDbContext&gt;(...);

// 2. مستودعات البيانات (Repositories)
builder.Services.AddScoped&lt;ITechnicianRepository, TechnicianRepository&gt;();
builder.Services.AddScoped&lt;IBookingRepository, BookingRepository&gt;();
builder.Services.AddScoped&lt;IInvoiceRepository, InvoiceRepository&gt;();
builder.Services.AddScoped&lt;IUserRepository, UserRepository&gt;();

// 3. طبقة الخدمات (Services)
builder.Services.AddScoped&lt;IAdminService, AdminService&gt;();
builder.Services.AddScoped&lt;ICustomerService, CustomerService&gt;();
builder.Services.AddScoped&lt;ITechnicianService, TechnicianService&gt;();

// 4. الـ 19 Validator الخاصين بـ FluentValidation
builder.Services.AddScoped&lt;IValidator&lt;VerifyTechnicianInputViewModel&gt;, VerifyTechnicianValidator&gt;();
// ... لباقي الـ 19 كلاس

// 5. الـ AutoMapper
builder.Services.AddAutoMapper(typeof(CustomerMappingProfile).Assembly);</code></pre>`
      },
      {
        num: 66,
        q: "ليه بنسجل Interface قصاد Class، مش الـ Class لوحده؟",
        proof: "Dependency Inversion Principle (DIP)",
        answer: `لتطبيق مبدأ <strong>Dependency Inversion Principle</strong>:
<ol>
  <li>الاعتماد على التجريد (Abstraction) بدلاً من الكلاسات الملموسة.</li>
  <li>إتاحة كتابة اختبارات آلية (Unit Tests) عن طريق عمل Mocking للـ Interface بسهولة.</li>
  <li>إمكانية تغيير الـ Implementation مستقبلاً دون تعديل الكلاسات التي تستهلكه.</li>
</ol>`
      },
      {
        num: 67,
        q: "اخترت Scoped ليه؟ وإمتى نستخدم Singleton أو Transient؟",
        proof: "Service Lifetimes in ASP.NET Core",
        answer: `<ul>
  <li><strong>Scoped:</strong> ينشئ نسخة واحدة لكل HTTP Request ويتم التخلص منها بنهايته. وهو الأنسب لخدمات الويب وقواعد البيانات لضمان اتساق العمليات في نفس الطلب.</li>
  <li><strong>Singleton:</strong> ينشئ كائن واحد فقط يعيش طوال فترة تشغيل السيرفر. نستخدمه للخدمات التي تحتفظ بحالة عامة مثل الإعدادات الثابتة أو الـ Memory Cache.</li>
  <li><strong>Transient:</strong> ينشئ كائن جديد تماماً في كل مرة يُطلب فيها. نستخدمه للكائنات الخفيفة عديمة الحالة (Stateless).</li>
</ul>`
      },
      {
        num: 68,
        q: "الـ AddDbContext بيسجل الـ Context بأنهي Lifetime؟ وليه؟",
        proof: "DbContext Scoped Lifetime",
        answer: `يسجله افتراضياً كـ <strong><code>Scoped</code></strong>.<br><br>
<strong>السبب:</strong> لأن الـ <code>DbContext</code> <strong>ليس Thread-Safe</strong>، وتسجيله كـ Scoped يضمن أن كل HTTP Request له نسخته المعزولة وتتبعه الخاص دون تداخل مع مستخدمين آخرين، ويتم إغلاق الاتصال بقاعدة البيانات تلقائياً فور انتهاء الطلب.`
      },
      {
        num: 69,
        q: "لو Service محتاجة Service تانية في الـ Constructor، مين بيوفرهالها؟",
        proof: "IoC Container Dependency Tree Resolution",
        answer: `الـ <strong>IoC Container</strong> المدمج في ASP.NET Core.<br>
يقوم تلقائياً بفحص شجرة التبعيات (Dependency Graph) وإنشاء الكائنات المطلوبة بالترتيب المنطقي الصحيح وحقنها في الـ Constructor دون أي تدخل يدوي.`
      },
      {
        num: 70,
        q: "لو مسحت سطر تسجيل Service من Program.cs، إيه اللي هيحصل؟",
        proof: "DI Resolution Error",
        answer: `سيفشل تشغيل السيرفر عند أول استدعاء لكنترولر يحتاج هذه الخدمة، وسيتم رمي استثناء Runtime واضح:
<pre dir="ltr"><code>System.InvalidOperationException: Unable to resolve service for type 'San3ty.Application.Interfaces.Repositories.ITechnicianRepository' while attempting to activate 'San3ty.Infrastructure.Services.AdminService'.</code></pre>`
      }
    ]
  },
  {
    id: "sec6",
    title: "6. الـ View (Razor)",
    description: "محرك العرض Razor، Strongly Typed Views، الـ Tag Helpers، الـ Partial Views، وفلسفة عرض الفاليديشن.",
    questions: [
      {
        num: 71,
        q: "وريني View فيه @model. ليه Strongly Typed مش ViewBag؟",
        proof: "src/San3ty.Web/Views/Admin/Technicians.cshtml",
        answer: `في أول سطر من <code>Views/Admin/Technicians.cshtml</code>:
<pre dir="ltr"><code>@model San3ty.Application.ViewModels.Admin.AdminTechnicianListViewModel</code></pre>
<strong>ليه Strongly Typed؟</strong>
<ol>
  <li><strong>Compile-Time Safety:</strong> أي خطأ إملائي في اسم الخاصية يكتشفه الـ Compiler فوراً أثناء الـ Build قبل تشغيل الموقع.</li>
  <li><strong>دعم IntelliSense:</strong> إكمال تلقائي للخصائص وسرعة في التطوير.</li>
  <li>تجنب أخطاء الـ Runtime الناتجة عن الـ Dynamic Types في <code>ViewBag</code>.</li>
</ol>`
      },
      {
        num: 72,
        q: "وريني الـ Layout. RenderBody بتعمل إيه؟ وفين _ViewStart؟",
        proof: "Views/Shared/_Layout.cshtml & _ViewStart.cshtml",
        answer: `الـ Layout موجود في <code>Views/Shared/_Layout.cshtml</code> و <code>_AdminLayout.cshtml</code>.<br>
الدالة <code>@RenderBody()</code> تحجز المكان الذي يتم فيه حقن كود الـ View الفرعية المستدعاة.<br>
وملف <code>Views/_ViewStart.cshtml</code> يحدد الـ Layout الافتراضي لكل الصفحات تلقائياً دون تكرار كود الاستدعاء في كل ملف.`
      },
      {
        num: 73,
        q: "وريني فورم معمول بالـ Tag Helpers. asp-for بيولد إيه في الـ HTML؟",
        proof: "Razor Tag Helpers Execution",
        answer: `في الفورم:
<pre dir="ltr"><code>&lt;input asp-for=\"FullName\" class=\"form-input\" /&gt;</code></pre>
يولد في الـ HTML النهائي:
<pre dir="ltr"><code>&lt;input id=\"FullName\" name=\"FullName\" type=\"text\" value=\"أحمد جمال\" class=\"form-input\" data-val=\"true\" data-val-required=\"الاسم مطلوب\" /&gt;</code></pre>
يقوم بربط الاسم والـ ID والقيمة الحالية وسمات التحقق تلقائياً لضمان نجاح الـ Model Binding.`
      },
      {
        num: 74,
        q: "وريني Dropdown. القائمة بتاعته جاية منين؟",
        proof: "Dropdown SelectList Binding",
        answer: `في الـ View:
<pre dir="ltr"><code>&lt;select asp-for=\"SelectedServiceId\" asp-items=\"Model.ServicesList\" class=\"form-select\"&gt;
    &lt;option value=\"\"&gt;-- اختر الخدمة --&lt;/option&gt;
&lt;/select&gt;</code></pre>
القائمة جاية من الـ ViewModel ومحملة كـ <code>IEnumerable&lt;SelectListItem&gt;</code> من السيرفيس، والـ Tag Helper <code>asp-for</code> يحدد العنصر المختار تلقائياً بناءً على قيمة <code>SelectedServiceId</code>.`
      },
      {
        num: 75,
        q: "وريني Partial View عندك. ليه عملته Partial؟",
        proof: "Partial Views Implementation",
        answer: `مثل <code>Views/Shared/_ValidationScriptsPartial.cshtml</code>.<br><br>
<strong>ليه عملناه Partial؟</strong>
لإعادة استخدام كود HTML متكرر في عدة صفحات، ومنع تكرار الكود (DRY Principle)، وتسهيل تعديل الكود من مكان مركزي واحد ينعكس على كل الصفحات المرتبطة به.`
      },
      {
        num: 76,
        q: "رسايل الـ Validation بتظهر في الـ View إزاي؟",
        proof: "asp-validation-for & summary",
        answer: `تظهر بطريقتين متكاملتين:
<ol>
  <li><strong>بجانب كل حقل:</strong>
    <pre dir="ltr"><code>&lt;span asp-validation-for=\"RejectionReason\" class=\"text-red-500 text-xs\"&gt;&lt;/span&gt;</code></pre>
  </li>
  <li><strong>ملخص أخطاء في أعلى الفورم:</strong>
    <pre dir="ltr"><code>&lt;div asp-validation-summary=\"ModelOnly\" class=\"text-red-600 font-bold\"&gt;&lt;/div&gt;</code></pre>
  </li>
</ol>`
      }
    ]
  },
  {
    id: "sec7",
    title: "7. الـ Web API والـ React",
    description: "الفروق الجوهرية بين MVC و APIs، الـ DTOs، الأمان بـ JWT، وسياسات CORS وإدارة الـ State.",
    questions: [
      {
        num: 77,
        q: "ليه عملت API وعندك MVC؟ مين اللي بيستخدمه؟",
        proof: "API vs MVC Architecture",
        answer: `<ul>
  <li>الـ <strong>MVC</strong> يخدم متصفح الويب بإرجاع واجهات HTML مجمعة على السيرفر (Server-Side Rendering).</li>
  <li>الـ <strong>Web API</strong> يرجع بيانات خام بتنسيق JSON، ويستخدمه عملاء مستقلين مثل: تطبيقات الهواتف الذكية (Flutter / React Native)، أو لوحات تحكم Single Page Applications (SPA).</li>
</ul>`
      },
      {
        num: 78,
        q: "وريني الـ Endpoints بتاعة Resource واحد في Swagger: الـ Verb والـ URL لكل عملية.",
        proof: "RESTful Endpoints Design",
        answer: `لإدارة مورد الفنيين (Technicians Resource):
<ul>
  <li><code>GET /api/technicians</code> &larr; جلب قائمة الفنيين.</li>
  <li><code>GET /api/technicians/{id}</code> &larr; جلب تفاصيل فني محدد.</li>
  <li><code>POST /api/technicians</code> &larr; إضافة فني جديد.</li>
  <li><code>PUT /api/technicians/{id}</code> &larr; تعديل بيانات فني بالكامل.</li>
  <li><code>DELETE /api/technicians/{id}</code> &larr; حذف فني.</li>
</ul>`
      },
      {
        num: 79,
        q: "إيه الفرق بين الـ API Controller والـ MVC Controller عندك؟",
        proof: "ControllerBase vs Controller",
        answer: `<ul>
  <li><strong>API Controller:</strong> يرث من <code>ControllerBase</code>، مزود بالسمة <code>[ApiController]</code>، ويرجع بيانات خام وأكواد حالة (مثل <code>Ok(data)</code>, <code>NotFound()</code>).</li>
  <li><strong>MVC Controller:</strong> يرث من كلاس <code>Controller</code>، يدعم محرك Razor، ويرجع واجهات مرئية (مثل <code>View(model)</code>).</li>
</ul>`
      },
      {
        num: 80,
        q: "اطلب عنصر مش موجود من Swagger: الـ API رجع Status Code كام؟ وبعد الـ POST بيرجع كام؟",
        proof: "HTTP Status Codes Standard",
        answer: `<ul>
  <li>عند طلب عنصر غير موجود: يرجع كود <strong><code>404 Not Found</code></strong>.</li>
  <li>بعد نجاح عملية الإضافة بـ POST: يرجع كود <strong><code>201 Created</code></strong> مع رابط المورد الجديد في الـ Location Header.</li>
  <li>في حالة وجود خطأ في البيانات المدخلة: يرجع كود <strong><code>400 Bad Request</code></strong>.</li>
</ul>`
      },
      {
        num: 81,
        q: "الـ API بيرجع الـ Entity ولا DTO؟ وليه؟",
        proof: "DTOs Pattern",
        answer: `يرجع <strong>DTOs (Data Transfer Objects)</strong> حصراً.<br><br>
<strong>السبب:</strong>
<ol>
  <li>منع تسريب أعمدة الجداول الحساسة ككلمات المرور والبيانات الشخصية.</li>
  <li>تجنب حدوث أخطاء <strong>Object Cycle / Circular References</strong> أثناء تحويل الكائنات إلى JSON بسبب الـ Navigation Properties.</li>
  <li>فصل عقد الواجهة (API Contract) عن التغييرات الداخلية في جداول قاعدة البيانات.</li>
</ol>`
      },
      {
        num: 82,
        q: "الـ API والـ MVC بيستخدموا نفس الـ Repository أو الـ Service؟ وريني.",
        proof: "Clean Architecture Reusability",
        answer: `نعم، بيستخدموا نفس الـ Repositories والـ Services تماماً.<br>
لأن منطق الأعمال والوصول لقاعدة البيانات مفصول في طبقات <code>Application</code> و <code>Infrastructure</code>، فيتم حقن نفس الـ Interfaces في كلا النوعين، مما يضمن تطبيق نفس القواعد بنسبة 100%.`
      },
      {
        num: 83,
        q: "وريني Component عندك في React. إيه الـ Props وإيه الـ State فيه؟",
        proof: "React Fundamentals",
        answer: `<ul>
  <li><strong>الـ Props:</strong> هي بيانات تُمرر من الكومبوننت الأب إلى الكومبوننت الابن، وتكون للقراءة فقط (Read-Only) ولا يستطيع الابن تعديلها مباشرة.</li>
  <li><strong>الـ State:</strong> هي البيانات والحالة الداخلية الخاصة بالكومبوننت نفسه، وعند تغييرها عبر دالة الـ Setter الخاصة بـ <code>useState</code> يقوم React بإعادة رسم الكومبوننت (Re-render).</li>
</ul>`
      },
      {
        num: 84,
        q: "بتجيب الداتا من الـ API فين وإزاي؟",
        proof: "Data Fetching in React",
        answer: `بنجيب الداتا جوه الـ Hook المسمى <code>useEffect</code> باستخدام مكتبة <code>axios</code> أو دالة <code>fetch</code>، ونحفظ النتيجة في الـ State:
<pre dir="ltr"><code>useEffect(() => {
    axios.get('/api/technicians')
         .then(res => setTechnicians(res.data))
         .catch(err => console.error(err));
}, []);</code></pre>`
      },
      {
        num: 85,
        q: "ليه useEffect هنا؟ والـ Dependency Array معناه إيه؟",
        proof: "React Side-Effects & Dependency Array",
        answer: `<ul>
  <li>نستخدم <strong><code>useEffect</code></strong> للتعامل مع العمليات الجانبية (Side Effects) مثل جلب البيانات من السيرفر بعد اكتمال رسم الكومبوننت.</li>
  <li><strong>الـ Dependency Array الفارغة <code>[]</code>:</strong> تعني تنفيذ الكود مرة واحدة فقط عند ظهور الكومبوننت على الشاشة (Component Mount). ولو وضعنا متغيراً بداخلها، فسيُعاد تنفيذ الكود كلما تغيرت قيمة ذلك المتغير.</li>
</ul>`
      },
      {
        num: 86,
        q: "وريني فورم: الداتا بتتبعت للـ API إزاي؟ وبتتعامل مع الأخطاء إزاي؟",
        proof: "Controlled Components & Form Submission",
        answer: `تُربط الحقول بالـ State عبر Controlled Inputs، وفي دالة <code>handleSubmit</code> نمنع السلوك الافتراضي بـ <code>e.preventDefault()</code>، ونرسل البيانات بـ <code>axios.post</code> داخل كتلة <code>try/catch</code>:
<pre dir="ltr"><code>try {
    await axios.post('/api/bookings', formData);
    navigate('/success');
} catch (error) {
    if (error.response?.status === 400) setErrors(error.response.data.errors);
}</code></pre>`
      },
      {
        num: 87,
        q: "الـ Token بعد الـ Login بتخزنه فين؟ وبتبعته مع كل Request إزاي؟",
        proof: "JWT Token Storage & Axios Interceptors",
        answer: `<ul>
  <li>يتم تخزينه في <strong><code>localStorage</code></strong> أو كـ <strong><code>HttpOnly Cookie</code></strong> (وهو الخيار الأكثر أماناً ضد XSS).</li>
  <li>يُرسل مع كل طلب في الـ Header عبر <strong>Axios Interceptor</strong>:
    <pre dir="ltr"><code>axios.interceptors.request.use(config => {
    const token = localStorage.getItem('token');
    if (token) config.headers.Authorization = \`Bearer \${token}\`;
    return config;
});</code></pre>
  </li>
</ul>`
      },
      {
        num: 88,
        q: "جالك Error CORS قبل كده؟ اتحل في الـ React ولا في الـ API؟",
        proof: "CORS Policy Configuration in Program.cs",
        answer: `نعم، <strong>ويتم حله دائماً في الـ API (السيرفر) وليس في React</strong>.<br>
لأن متصفح الويب هو من يمنع الاتصال بين نطاقين مختلفين إلا إذا سمح السيرفر بذلك.<br>
الحل بإضافة سياسة CORS في <code>Program.cs</code>:
<pre dir="ltr"><code>builder.Services.AddCors(options => {
    options.AddPolicy(\"AllowReactApp\", policy =>
        policy.WithOrigins(\"http://localhost:3000\").AllowAnyHeader().AllowAnyMethod());
});
// ...
app.UseCors(\"AllowReactApp\");</code></pre>`
      }
    ]
  }
];

function generateHtml() {
  let html = `<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <title>مرجع أسئلة المتابعة والمناقشة الشامل - مشروع صنعتي (San3ty)</title>
    <style>
        @page {
            size: A4;
            margin: 14mm 12mm 14mm 12mm;
            @bottom-right {
                content: counter(page);
                font-size: 9pt;
                font-family: 'Segoe UI', Tahoma, sans-serif;
            }
        }
        * {
            box-sizing: border-box;
            -webkit-print-color-adjust: exact;
            print-color-adjust: exact;
        }
        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background-color: #f8fafc;
            color: #0f172a;
            line-height: 1.6;
            margin: 0;
            padding: 0;
            font-size: 10.5pt;
        }
        .container {
            max-width: 100%;
            margin: 0 auto;
        }
        
        /* Header Cover */
        .cover {
            background: linear-gradient(135deg, #0f172a 0%, #1e293b 100%);
            color: #ffffff;
            padding: 30px;
            border-radius: 16px;
            margin-bottom: 25px;
            border-bottom: 4px solid #3b82f6;
            page-break-after: avoid;
        }
        .cover h1 {
            margin: 0 0 10px 0;
            font-size: 22pt;
            font-weight: 900;
            color: #ffffff;
        }
        .cover p {
            margin: 0;
            color: #94a3b8;
            font-size: 11pt;
            font-weight: 600;
        }
        .badge-bar {
            display: flex;
            gap: 10px;
            margin-top: 15px;
            flex-wrap: wrap;
        }
        .badge {
            background: rgba(255, 255, 255, 0.1);
            border: 1px solid rgba(255, 255, 255, 0.2);
            padding: 4px 12px;
            border-radius: 20px;
            font-size: 9pt;
            font-weight: bold;
            color: #e2e8f0;
        }

        /* Section Styling */
        .section-header {
            background: #ffffff;
            border-right: 6px solid #2563eb;
            padding: 14px 18px;
            border-radius: 8px;
            margin: 28px 0 16px 0;
            box-shadow: 0 1px 3px rgba(0,0,0,0.05);
            page-break-before: auto;
            page-break-after: avoid;
        }
        .section-header h2 {
            margin: 0 0 4px 0;
            font-size: 14pt;
            color: #1e3a8a;
            font-weight: 800;
        }
        .section-header p {
            margin: 0;
            font-size: 9.5pt;
            color: #64748b;
        }

        /* Question Card */
        .q-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 16px;
            margin-bottom: 16px;
            page-break-inside: avoid;
            box-shadow: 0 1px 2px rgba(0,0,0,0.03);
        }
        .q-title-row {
            display: flex;
            align-items: flex-start;
            gap: 12px;
            margin-bottom: 10px;
        }
        .q-number {
            background: #2563eb;
            color: #ffffff;
            font-weight: 900;
            font-size: 10pt;
            min-width: 30px;
            height: 30px;
            border-radius: 8px;
            display: flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
        }
        .q-text {
            font-size: 11.5pt;
            font-weight: 800;
            color: #0f172a;
            margin: 0;
            line-height: 1.4;
        }
        .q-proof {
            display: inline-block;
            background: #f1f5f9;
            color: #475569;
            border: 1px solid #cbd5e1;
            padding: 2px 8px;
            border-radius: 6px;
            font-size: 8.5pt;
            font-weight: 700;
            margin-bottom: 10px;
            direction: ltr;
            text-align: left;
        }
        .q-answer {
            color: #334155;
            font-size: 10.5pt;
            line-height: 1.65;
            margin-top: 6px;
            border-top: 1px dashed #e2e8f0;
            padding-top: 10px;
        }
        .q-answer ul, .q-answer ol {
            margin: 8px 0;
            padding-right: 22px;
        }
        .q-answer li {
            margin-bottom: 6px;
        }

        /* Code snippets */
        pre {
            background: #0f172a;
            color: #f8fafc;
            padding: 10px 14px;
            border-radius: 8px;
            font-family: 'Consolas', 'Fira Code', monospace;
            font-size: 9pt;
            overflow-x: auto;
            direction: ltr;
            text-align: left;
            margin: 8px 0;
            line-height: 1.45;
        }
        code {
            font-family: 'Consolas', 'Fira Code', monospace;
            background: #f1f5f9;
            color: #0369a1;
            padding: 2px 6px;
            border-radius: 4px;
            font-size: 9pt;
            direction: ltr;
            display: inline-block;
        }
        pre code {
            background: transparent;
            color: inherit;
            padding: 0;
            display: block;
        }
        
        .footer-note {
            text-align: center;
            color: #64748b;
            font-size: 9pt;
            margin-top: 30px;
            border-top: 1px solid #cbd5e1;
            padding-top: 12px;
        }
    </style>
</head>
<body>
    <div class="container">
        <!-- Cover -->
        <div class="cover">
            <h1>مرجع أسئلة المتابعة والمناقشة الشامل</h1>
            <p>مشروع منصة الخدمات الحرفية والصيانة المنزلية — صنعتي (San3ty)</p>
            <div class="badge-bar">
                <span class="badge">.NET 8 Clean Architecture</span>
                <span class="badge">Entity Framework Core 8</span>
                <span class="badge">Repository Pattern</span>
                <span class="badge">FluentValidation 11.9.0</span>
                <span class="badge">88 سؤال وإجابة نموذجية بالكود</span>
            </div>
        </div>
`;

  sections.forEach((sec, sIdx) => {
    html += `
        <!-- Section Header -->
        <div class="section-header">
            <h2>${sec.title}</h2>
            <p>${sec.description}</p>
        </div>
    `;

    sec.questions.forEach((q) => {
      html += `
        <!-- Question Card -->
        <div class="q-card">
            <div class="q-title-row">
                <div class="q-number">${q.num}</div>
                <h3 class="q-text">${q.q}</h3>
            </div>
            <div>
                <span class="q-proof">📍 الدليل من مشروعنا: ${q.proof}</span>
            </div>
            <div class="q-answer">
                ${q.answer}
            </div>
        </div>
      `;
    });
  });

  html += `
        <div class="footer-note">
            تم إعداد وتنسيق هذا المرجع الشامل بناءً على الكود الفعلي والمعمارية المطبقة في مشروع <strong>San3ty</strong> — جاهز تماماً للمناقشة والمذاكرة.
        </div>
    </div>
</body>
</html>`;

  return html;
}

const htmlContent = generateHtml();
const htmlFilePath = path.join(__dirname, 'San3ty_Viva_Questions_And_Answers.html');
const pdfFilePath = path.join(__dirname, 'San3ty_Viva_Questions_And_Answers.pdf');

fs.writeFileSync(htmlFilePath, htmlContent, 'utf8');
console.log(`HTML generated successfully at: ${htmlFilePath}`);

// Compile to PDF using Chrome Headless
try {
  console.log("Compiling PDF with Chrome Headless...");
  const chromePath = 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';
  const fileUrl = 'file:///' + htmlFilePath.replace(/\\/g, '/').replace(/ /g, '%20');
  
  const cmd = `"${chromePath}" --headless=new --disable-gpu --no-pdf-header-footer --print-to-pdf="${pdfFilePath}" "${fileUrl}"`;
  console.log(`Executing command: ${cmd}`);
  execSync(cmd);
  
  if (fs.existsSync(pdfFilePath)) {
    const stats = fs.statSync(pdfFilePath);
    console.log(`PDF compiled successfully! File size: ${stats.size} bytes.`);
  } else {
    console.error("PDF file was not found after execution.");
  }
} catch (err) {
  console.error("Error generating PDF:", err.message);
}
