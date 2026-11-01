مستند مواصفات الكلاسات
Class Specifications Document
منصة حجز خدمات الصيانة المنزلية San3ty (صنعتي)
Version 1.4 (Final)  |  18 أكتوبر 2026
التقنية: Full Stack .NET  |  مبني على SRS Version 2.4 (Final) وتصميم Stitch
إعداد فريق العمل: أحمد جمال، شهد الشاذلي، أروى محمود، مريم أيمن، محمود عبد القادر، سلمى محمود
إشراف: م/ عبد الرحمن شعبان
A DEPI Training Project — Digital Egypt Pioneers Initiative
1. مقدمة
المستند ده بيوصف السيستم بعقلية Object-Oriented Design: كل كلاس بيتوثّق في 3 حاجات: التعريف (Definition)، السلوك جوه السيستم (Behaviors)، والعلاقات مع الكلاسات التانية (Relations). الهدف إنه يبقى الأساس اللي بنديه للـ AI في مرحلة AI-Driven Development عشان الكود يطلع متسق.
المصادر: وثيقة SRS (Version 2.4) وشاشات Stitch (35 شاشة). أي متطلب مذكور بكوده (REQ-x.x) للرجوع للـ SRS.
ملخص التصميم
25 كلاس أساسي (Domain Classes) + 24 Enum.
طبقة خدمات (Application Services) فيها 10 كلاسات + 3 Interfaces (بوابة الدفع، تحليل الصور، إرسال الإيميل).
الوراثة: User ← Customer, Technician, Admin.
الكلاس المركزي هو Booking، وحوله الفاتورة والدفع والضمان والشكاوى والتقييم.
الـ DateTime: أول حقل تاريخ (الإنشاء/التسجيل) في كل كلاس مش Nullable، وباقي حقول التاريخ DateTime? (Nullable). الكلاسات اللي مفيهاش تاريخ إنشاء (Customer و Admin و Refund) كل تواريخها Nullable.
اللغة المستخدمة في الأسماء: English (PascalCase) بما يناسب C# و ASP.NET Core.
2. مخططات الكلاسات (Class Diagrams)
الرموز: مثلث مفرغ = وراثة، معين مصمت = Composition (الجزء بيتحذف مع الكل)، خط عادي = Association، سهم منقّط = Dependency (كلاس بينادي كلاس). الكتابة على الخط بتوضح عدد العلاقة: 1:1 (واحد لواحد)، 1:M (واحد لكتير)، M:1 (كتير لواحد)، M:M (كتير لكتير). الحرف الأول للكلاس اللي الخط خارج منه، والتاني للكلاس اللي الخط داخل عليه.
2.1 المستخدمون والملف المهني
2.2 دورة الحجز وما بعدها
2.3 الجانب المالي
2.4 طبقة الخدمات (مين بينادي مين)
3. الـ Enums
Enum
القيم
AccountStatus
Active, Suspended
VerificationStatus
Pending, Verified, Rejected
DocumentType
PersonalPhoto, NationalId
DocReviewStatus
Pending, Accepted, NeedsReupload
OtpPurpose
Registration, PasswordReset
SlotType
Available, Blocked
TimeSlot
Morning (10 ص – 1 م), Afternoon (2 م – 5 م), Evening (6 م – 9 م)
BookingStatus
Pending, Accepted, Rejected, Rescheduled, Confirmed, InProgress, Completed, Cancelled
CancelledBy
Customer, Technician
MediaType
Image, Video
ExtraCostStatus
Pending, Approved, Paid, Rejected
ItemType
InspectionFee, Repair, SparePart, ExtraCost, Other
InvoicePaymentStatus
Unpaid, Paid
PaymentType
Deposit, ExtraCost, Balance
PaymentStatus
Pending, Succeeded, Failed, Refunded, PartiallyRefunded
RefundReason
CustomerCancelEarly, CustomerCancelLate, TechnicianCancel, ComplaintResolution
RefundStatus
Pending, Completed, Failed
TransactionType
DepositPayment, ExtraCostPayment, BalancePayment, Refund, PlatformCommission, TechnicianEarning, CancellationFeeShare, Withdrawal
WithdrawalStatus
Pending, Approved, Rejected
WarrantyStatus
Pending, Approved, Rejected, Completed
ResolutionType
FreeReplacementVisit, Refund, SupervisorInspection
Severity
Normal, Severe
ComplaintStatus
Open, UnderReview, Resolved, Rejected
ViolationType
LateCancellation
4. مواصفات الكلاسات (Class Specs)
4.1 User — المستخدم (كلاس أب مجرد)
التعريف (Definition): الكلاس الأب لكل من يستخدم المنصة. بيحمل البيانات المشتركة (الاسم، الهاتف، كلمة المرور) وعمليات الدخول والتسجيل. مش بيتعمل منه Object مباشرة، فقط من الكلاسات الابن.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
المعرّف الأساسي (PK)
FullName
string
الاسم بالكامل
PhoneNumber
string
رقم الهاتف، فريد (للتواصل بين العميل والصنايعي)
Email
string
إجباري وفريد، بيتبعتله رمز OTP ورابط/رمز استعادة كلمة المرور (REQ-1.1, 1.5, 1.7)
PasswordHash
string
كلمة المرور مشفّرة (NFR-08)
AccountStatus
AccountStatus
Active / Suspended
IsEmailVerified
bool
اتأكد الإيميل برمز OTP؟ (REQ-1.5)
CreatedAt
DateTime
تاريخ إنشاء الحساب
EmailVerifiedAt
DateTime?
وقت التحقق
PreferredLanguage
string
ar / en (بند 6.2)
السلوك (Behaviors)
الميثود
الوظيفة
Register()
إنشاء الحساب (بيتفعّل بعد التحقق من OTP)
Login() / Logout()
تسجيل الدخول والخروج
UpdateProfile()
تعديل البيانات الشخصية
ChangePassword()
تغيير كلمة المرور
ResetPassword(code, newPassword)
استعادة كلمة المرور بعد التحقق من الرمز المبعوت على الإيميل (REQ-1.7)
SwitchLanguage(lang)
التبديل بين العربي والإنجليزي
العلاقات (Relations)
Inheritance: Customer و Technician و Admin بيرثوا منه.
Composition: User 1:M Notification.
Composition: User 1:M OtpVerification.
4.2 Customer — العميل
التعريف (Definition): العميل اللي بيدوّر على صنايعي ويحجز خدمة. بيضيف على User بياناته السكنية وموافقته على الشروط قبل أول حجز (بند 6.4).
الخصائص (Attributes)
الاسم
النوع
الوصف
Governorate
string
المحافظة
District
string
المنطقة / الحي
AddressDetails
string
العنوان بالتفصيل
TermsAcceptedAt
DateTime?
وقت الموافقة على الشروط وسياسة الإلغاء
السلوك (Behaviors)
الميثود
الوظيفة
SearchTechnicians(filter)
بحث وفلترة بالمنطقة والتقييم والخبرة والتوفر (REQ-2.1)
CreateBooking(dto)
إرسال طلب حجز مع دفع مبلغ تأكيد الحجز (بعد قفل الموعد مؤقتاً 10 دقايق)
CancelBooking(id)
إلغاء حجز (يمرّ على سياسة الإلغاء)
PayRemaining(invoiceId)
سداد باقي الفاتورة
ApproveExtraCost(id) / RejectExtraCost(id)
الرد على طلب تكلفة إضافية (الموافقة بتفتح الدفع الفوري)
RequestWarranty(invoiceItemId, desc)
طلب ضمان على بند إصلاح محدد في الفاتورة
SubmitReview(bookingId, rating, comment)
تقييم الصنايعي
SubmitComplaint(dto)
تقديم شكوى
GetBookingHistory()
سجل الحجوزات والفواتير
العلاقات (Relations)
Inheritance: يرث من User.
Association: Customer 1:M Booking.
Association: Customer 1:M Review و Complaint و WarrantyRequest.
4.3 Technician — الصنايعي
التعريف (Definition): الفني المسجّل. بيبدأ Pending لحد ما الأدمن يوثّقه (REQ-1.3). مش بيحدد سعر الكشف بنفسه: بيتطبق عليه تلقائياً سعر الكشف الموحد للتخصص اللي الأدمن بيحدده (REQ-8.6)، وده نفسه مبلغ تأكيد الحجز (REQ-5.2).
الخصائص (Attributes)
الاسم
النوع
الوصف
ServiceId
int
تخصص الصنايعي (FK → Service)، تخصص واحد
YearsOfExperience
int
سنوات الخبرة
Bio
string
نبذة مهنية
ProfilePhotoUrl
string
الصورة الشخصية
VerificationStatus
VerificationStatus
Pending / Verified / Rejected
AverageRating
decimal
متوسط التقييم (محسوب من Review)
السلوك (Behaviors)
الميثود
الوظيفة
SubmitVerificationDocuments(docs)
رفع المستندات
UpdateProfile()
تجهيز الملف الشخصي وتعديله
AddServiceArea(area)
إضافة منطقة عمل
SetAvailability(slots) / BlockSlot(slot, reason)
إدارة المواعيد (REQ-7.1, 7.2)
AcceptBooking(id) / RejectBooking(id, reason)
الرد على الطلب
ProposeReschedule(id, date, slot)
اقتراح موعد بديل
CancelBooking(id, reason)
إلغاء حجز مؤكد
StartService(id)
بدء التنفيذ (In Progress)
RequestExtraCost(bookingId, desc, amount)
طلب تكلفة إضافية
IssueInvoice(bookingId, items)
إصدار الفاتورة
RequestWithdrawal(amount)
طلب سحب من المحفظة
العلاقات (Relations)
Inheritance: يرث من User.
Composition: Technician 1:M TechnicianDocument و ServiceArea.
Composition: Technician 1:M AvailabilitySlot و Violation.
Composition: Technician 1:1 Wallet.
Association: Technician M:1 Service (تخصص واحد).
Association: Technician 1:M Booking و Review.
4.4 Admin — الأدمن
التعريف (Definition): المشرف على المنصة. مفيش attributes إضافية غير اللي في User. قيمته في الصلاحيات (بند 4.8).
الخصائص (Attributes)
الاسم
النوع
الوصف
LastLoginAt
DateTime?
آخر دخول
السلوك (Behaviors)
الميثود
الوظيفة
ApproveTechnician(id) / RejectTechnician(id, reason)
اعتماد أو رفض التوثيق
RequestReupload(docId, note)
طلب إعادة رفع مستند
SuspendUser(id, reason) / ReactivateUser(id)
تعليق وإعادة تفعيل حساب
ManageService(...)
إضافة وتعديل وتفعيل التخصصات
SetInspectionFee(serviceId, fee)
تحديد سعر الكشف الموحد للتخصص (REQ-8.6)
SetCommissionRate(rate)
تعديل نسبة العمولة (REQ-8.2)
ReviewWithdrawal(id, approve, reason)
الموافقة على السحب أو رفضه
ResolveComplaint(id, resolution)
اتخاذ قرار حل الشكوى منفرداً (REQ-6.4)
DeleteReview(id)
إخفاء أو حذف تقييم مخالف
ViewReports(range)
تقارير العمولات والمدفوعات (REQ-8.4)
العلاقات (Relations)
Inheritance: يرث من User.
Association: Admin 1:M WithdrawalRequest (reviewedBy).
Association: Admin 1:M CommissionSetting (changedBy).
4.5 TechnicianDocument — مستند الصنايعي
التعريف (Definition): مستند توثيق واحد (صورة شخصية أو بطاقة). دي البيانات الخاصة (Private Data) اللي بتظهر للأدمن بس (REQ-1.4)، ومخزّنة مشفّرة.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TechnicianId
int
FK → Technician
DocumentType
DocumentType
PersonalPhoto / NationalId
FileUrl
string
مسار الملف المشفّر
UploadedAt
DateTime
وقت الرفع
ReviewStatus
DocReviewStatus
Pending / Accepted / NeedsReupload
ReviewNote
string?
ملاحظة الأدمن
السلوك (Behaviors)
الميثود
الوظيفة
Accept()
قبول المستند
RequestReupload(note)
طلب إعادة الرفع
العلاقات (Relations)
Composition: يتبع Technician واحد ويتحذف بحذفه.
4.6 Service — الخدمة / التخصص
التعريف (Definition): التخصص المتاح على المنصة (سباكة، كهرباء، تكييف...). الأدمن هو اللي بيديره من شاشة الخدمات، وهو اللي بيحدد سعر الكشف الموحد لكل التخصص.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
NameAr
string
الاسم بالعربي
NameEn
string
Slug / Code، مثل pest-control
IconName
string
أيقونة التخصص
InspectionFee
decimal
سعر الكشف الموحد لكل الصنايعية في التخصص، الأدمن بيحدده (REQ-8.6)
IsActive
bool
مفعّل / غير مفعّل
السلوك (Behaviors)
الميثود
الوظيفة
Activate() / Deactivate()
تفعيل وتعطيل التخصص
UpdateInspectionFee(fee)
تغيير السعر الموحد (بيسري على الحجوزات الجديدة بس)
UpdateDetails(...)
تعديل البيانات
العلاقات (Relations)
Association: Service 1:M Technician.
Association: Service 1:M Booking.
4.7 ServiceArea — منطقة العمل
التعريف (Definition): منطقة بيغطيها الصنايعي، عشان الفلترة بالمنطقة (REQ-2.1).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TechnicianId
int
FK
Governorate
string
المحافظة
District
string
المنطقة
السلوك (Behaviors)
الميثود
الوظيفة
Covers(governorate, district)
هل المنطقة دي ضمن التغطية؟
العلاقات (Relations)
Composition: يتبع Technician واحد.
4.8 AvailabilitySlot — فترة التوفر
التعريف (Definition): فترة زمنية في تقويم الصنايعي: متاحة، أو مغلقة لموعد خارجي (REQ-7.1, 7.2).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TechnicianId
int
FK
StartTime
DateTime
بداية الفترة
EndTime
DateTime?
نهايتها
SlotType
SlotType
Available / Blocked
Reason
string?
سبب الإغلاق
IsLocked
bool
الموعد مقفول مؤقتاً أثناء دفع عميل؟ (REQ-3.5)
LockedByCustomerId
int?
العميل اللي قافل الموعد حالياً
LockExpiresAt
DateTime?
وقت انتهاء القفل (10 دقايق من الوصول لشاشة الدفع)
السلوك (Behaviors)
الميثود
الوظيفة
Overlaps(other)
تداخل مع فترة تانية؟
Block(reason) / Release()
إغلاق أو إتاحة الفترة
Lock(customerId)
قفل مؤقت للموعد 10 دقايق (Soft Lock)
Unlock()
فك القفل: نجح الدفع أو فشل أو انتهت المدة
IsLockExpired(now)
انتهت مدة القفل؟
IsBookable()
تظهر للعميل كمتاحة؟ (مش مغلقة ومش مقفولة مؤقتاً)
العلاقات (Relations)
Composition: يتبع Technician واحد.
Dependency: الحجز لما يبقى Confirmed بيقفل الفترة تلقائياً.
Dependency: BookingService هو اللي بيقفل ويفك قفل الموعد (REQ-3.5) عشان محدش يحجز نفس الموعد في نفس اللحظة.
4.9 Booking — الحجز (الكلاس الأساسي)
التعريف (Definition): طلب حجز من عميل لصنايعي، ويمثل دورة حياة الخدمة كلها: Pending → Accepted/Rejected/Rescheduled → Confirmed → In Progress → Completed أو Cancelled (REQ-3.4). كلاس مركزي وأغلب الكلاسات بتتعلق بيه.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
OrderNumber
string
رقم الطلب الظاهر للمستخدم، مثل ORD-7721
CustomerId
int
FK
TechnicianId
int
FK
ServiceId
int
FK
ProblemDescription
string
وصف العطل
Governorate / District / AddressDetails
string
موقع المعاينة
CreatedAt
DateTime
تاريخ إنشاء الحجز
PreferredDate
DateTime?
اليوم المفضل
PreferredTimeSlot
TimeSlot
الفترة الزمنية للزيارة
ConfirmedDateTime
DateTime?
الموعد النهائي بعد المكالمة
Status
BookingStatus
حالة الحجز
DepositAmount
decimal
نسخة من سعر الكشف الموحد للتخصص (Service.InspectionFee) وقت الحجز
CancelledBy
CancelledBy?
Customer / Technician
CancellationReason
string?
سبب الإلغاء
CompletedAt
DateTime?
وقت إتمام الحجز، ومنه بتبدأ مدة الضمان
السلوك (Behaviors)
الميثود
الوظيفة
Accept() / Reject(reason)
رد الصنايعي
Reschedule(date, slot)
اقتراح موعد بديل
Confirm(finalDateTime)
تأكيد الحجز بعد المكالمة (REQ-3.3)
Start()
In Progress
Complete()
Completed
Cancel(by, reason)
إلغاء الحجز
CanTransitionTo(status)
يمنع أي انتقال حالة غير مسموح
IsWarrantyActive(now)
الضمان لسه ساري؟ (7 أيام من CompletedAt)
العلاقات (Relations)
Association: Booking M:1 Customer و Technician و Service.
Composition: Booking 1:M BookingMedia و ExtraCostRequest.
Association: Booking 1:1 Invoice.
Association: Booking 1:M Payment (مبلغ تأكيد + تكلفة إضافية + متبقي).
Association: Booking 1:1 Review.
Association: Booking 1:M WarrantyRequest و Complaint.
4.10 BookingMedia — مرفقات الحجز
التعريف (Definition): صورة أو فيديو للعطل مرفق مع الطلب. الصورة ممكن تتحلل بالـ AI لاقتراح التخصص (REQ-9.1).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK
FileUrl
string
مسار الملف
MediaType
MediaType
Image / Video
AiSuggestedServiceId
int?
التخصص المقترح من الـ AI، والعميل حر يعدّله
السلوك (Behaviors)
الميثود
الوظيفة
RequestAiAnalysis()
تنادي IAiImageAnalyzer
العلاقات (Relations)
Composition: يتبع Booking واحد.
4.11 ExtraCostRequest — طلب تكلفة إضافية
التعريف (Definition): لما الصنايعي يكتشف عطل إضافي أثناء المعاينة، لازم يطلب موافقة العميل ويتدفع فوراً قبل التنفيذ (سيناريو 2.9). بعد نجاح الدفع بيتضاف كبند في الفاتورة.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK
Description
string
وصف العطل الإضافي
Amount
decimal
التكلفة المقترحة
ImageUrl
string?
صورة توضيحية
Status
ExtraCostStatus
Pending / Approved / Paid / Rejected
RequestedAt
DateTime
وقت الطلب
RespondedAt
DateTime?
وقت رد العميل
PaidAt
DateTime?
وقت نجاح سداد التكلفة (REQ-4.6)
السلوك (Behaviors)
الميثود
الوظيفة
Approve()
موافقة العميل (وبعدها يتنادى الدفع الفوري)
MarkPaid()
بعد نجاح الدفع: يتضاف كبند ExtraCost في الفاتورة ويبدأ التنفيذ
Reject()
رفض العميل
العلاقات (Relations)
Composition: يتبع Booking واحد.
Association: ExtraCostRequest 1:1 Payment (اختياري، دفعة التكلفة الإضافية).
4.12 Invoice — الفاتورة
التعريف (Definition): الفاتورة النهائية اللي بيصدرها الصنايعي. بتحسب الإجمالي والمتبقي بعد خصم العربون، والعمولة وصافي الصنايعي (REQ-4.1 لـ 4.4، REQ-5.4 لـ 5.6).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK (1:1)
InspectionFee
decimal
رسوم الكشف
RepairCost
decimal
تكلفة المصنعية
TotalAmount
decimal
الإجمالي
DepositPaid
decimal
مبلغ تأكيد الحجز المدفوع سابقاً
ExtraCostPaid
decimal
التكاليف الإضافية اللي اتدفعت فوراً أثناء التنفيذ
RemainingAmount
decimal
المتبقي على العميل = الإجمالي − مبلغ التأكيد − التكاليف الإضافية المدفوعة
CommissionRate
decimal
نسبة العمولة وقت الإصدار (نسخة ثابتة)
CommissionAmount
decimal
قيمة العمولة
NetToTechnician
decimal
الصافي للصنايعي
TechnicalNotes
string?
ملاحظات فنية للعميل
PaymentStatus
InvoicePaymentStatus
Unpaid / Paid
IssuedAt
DateTime
وقت الإصدار
السلوك (Behaviors)
الميثود
الوظيفة
CalculateTotal()
مجموع كل البنود
CalculateRemaining()
الإجمالي ناقص مبلغ التأكيد وناقص التكاليف الإضافية المدفوعة
CalculateCommission(rate)
15% من الإجمالي
CalculateNet()
الإجمالي ناقص العمولة
MarkPaid()
بعد نجاح سداد المتبقي
العلاقات (Relations)
Association: Invoice 1:1 Booking.
Composition: Invoice 1:M InvoiceItem.
Association: Invoice 1:M Payment.
4.13 InvoiceItem — بند فاتورة
التعريف (Definition): بند واحد في الفاتورة: كشف، مصنعية، قطعة غيار، أو تكلفة إضافية موافق عليها. بيسمح بتفصيل الفاتورة زي ما الـ SRS طالب (قطع الغيار).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
InvoiceId
int
FK
ItemType
ItemType
InspectionFee / Repair / SparePart / ExtraCost / Other
Description
string
وصف البند
Amount
decimal
القيمة
السلوك (Behaviors)
الميثود
الوظيفة
-
كلاس بيانات، مفيش سلوك
العلاقات (Relations)
Composition: يتبع Invoice واحدة.
Association: InvoiceItem 1:M WarrantyRequest (الضمان بيرتبط ببند محدد).
4.14 Payment — عملية الدفع
التعريف (Definition): عملية دفع إلكتروني واحدة (مبلغ تأكيد أو تكلفة إضافية أو متبقي) عبر بوابة الدفع. النظام مش بيخزن بيانات البطاقة، بس مرجع العملية من البوابة (NFR-10).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK
InvoiceId
int?
FK، فاضي في حالة مبلغ تأكيد الحجز والتكلفة الإضافية
ExtraCostRequestId
int?
FK، لو الدفعة لتكلفة إضافية
PaymentType
PaymentType
Deposit / ExtraCost / Balance
Amount
decimal
المبلغ
Status
PaymentStatus
Pending / Succeeded / Failed / Refunded / PartiallyRefunded
GatewayReference
string?
مرجع العملية عند البوابة
FailureReason
string?
سبب الفشل
CreatedAt
DateTime
وقت إنشاء العملية
PaidAt
DateTime?
وقت نجاح الدفع
السلوك (Behaviors)
الميثود
الوظيفة
MarkSucceeded(ref)
نجاح الدفع
MarkFailed(reason)
فشل أو رفض من البنك (REQ-5.13)
IsRefundable()
ينفع يتعمل له استرداد؟
العلاقات (Relations)
Association: Payment M:1 Booking.
Association: Payment M:1 Invoice.
Composition: Payment 1:M Refund.
Association: Payment M:1 ExtraCostRequest (اختياري).
4.15 Refund — الاسترداد
التعريف (Definition): استرداد كامل أو جزئي للعميل بناءً على سياسة الإلغاء أو حل شكوى.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
PaymentId
int
FK
Amount
decimal
المبلغ المسترد
Reason
RefundReason
CustomerCancelEarly / CustomerCancelLate / TechnicianCancel / ComplaintResolution
Status
RefundStatus
Pending / Completed / Failed
GatewayReference
string?
مرجع البوابة
ProcessedAt
DateTime?
وقت التنفيذ
السلوك (Behaviors)
الميثود
الوظيفة
MarkCompleted(ref)
تم الاسترداد
MarkFailed(reason)
فشل الاسترداد
العلاقات (Relations)
Composition: يتبع Payment واحدة.
4.16 Wallet — محفظة الصنايعي
التعريف (Definition): رصيد الصنايعي داخل المنصة. بتتحوّل له مستحقاته بعد العمولة، ومنها بيطلب السحب (REQ-5.6, 5.7). الرصيد لا يقل عن صفر أبداً.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TechnicianId
int
FK (1:1)
Balance
decimal
الرصيد الحالي
UpdatedAt
DateTime
آخر تحديث
السلوك (Behaviors)
الميثود
الوظيفة
Credit(amount, bookingId)
إضافة مستحقات
Debit(amount)
خصم عند الموافقة على السحب
CanWithdraw(amount)
الرصيد كافي؟ (والحد الأدنى TBD-03)
العلاقات (Relations)
Composition: Wallet 1:1 Technician.
Composition: Wallet 1:M WithdrawalRequest.
Association: Wallet 1:M FinancialTransaction.
4.17 FinancialTransaction — سجل المعاملات المالية
التعريف (Definition): سجل تدقيق دائم وغير قابل للتعديل أو الحذف لكل حركة مالية (REQ-5.14, NFR-12). أي عملية مالية في النظام بتتسجل هنا.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TransactionType
TransactionType
DepositPayment / ExtraCostPayment / BalancePayment / Refund / PlatformCommission / TechnicianEarning / CancellationFeeShare / Withdrawal
Amount
decimal
القيمة
BookingId
int?
FK اختياري
PaymentId
int?
FK اختياري
WalletId
int?
FK اختياري
Description
string
وصف
CreatedAt
DateTime
الوقت
السلوك (Behaviors)
الميثود
الوظيفة
Record(...) (static)
الإضافة فقط. مفيش Update ولا Delete
العلاقات (Relations)
Association: يتبع Wallet و Payment (اختياري).
4.18 WithdrawalRequest — طلب سحب
التعريف (Definition): طلب من الصنايعي لسحب جزء من رصيده، والأدمن بيراجعه (REQ-5.7, 8.3).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
WalletId
int
FK
Amount
decimal
المبلغ المطلوب
Status
WithdrawalStatus
Pending / Approved / Rejected
RejectionReason
string?
سبب الرفض
RequestedAt
DateTime
وقت الطلب
ReviewedByAdminId
int?
الأدمن المراجع
ReviewedAt
DateTime?
وقت المراجعة
السلوك (Behaviors)
الميثود
الوظيفة
Approve(adminId)
موافقة وخصم من المحفظة
Reject(adminId, reason)
رفض مع السبب
Validate(minAmount)
التحقق من الحد الأدنى (TBD-03)
العلاقات (Relations)
Composition: يتبع Wallet واحدة.
Association: M:1 Admin (المراجع).
4.19 CommissionSetting — إعداد العمولة
التعريف (Definition): نسبة عمولة المنصة (الافتراضي 15%). التعديل بيأثر على الفواتير الجديدة بس؛ الفواتير القديمة بتحتفظ بنسبتها.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
Rate
decimal
النسبة، 0.15 افتراضياً
EffectiveFrom
DateTime
سريان النسبة
ChangedByAdminId
int
الأدمن اللي غيّرها
السلوك (Behaviors)
الميثود
الوظيفة
GetCurrent() (static)
النسبة الحالية
العلاقات (Relations)
Association: M:1 Admin.
4.20 Review — التقييم
التعريف (Definition): تقييم العميل للصنايعي بعد إتمام الخدمة، مرة واحدة لكل حجز (REQ-6.3).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK (1:1)
CustomerId
int
FK
TechnicianId
int
FK
Rating
int
1 إلى 5
Comment
string?
التعليق
IsHidden
bool
الأدمن يقدر يخفيه لو مخالف (REQ-8.1)
CreatedAt
DateTime
التاريخ
السلوك (Behaviors)
الميثود
الوظيفة
Submit()
مسموح فقط لحجز Completed ومرة واحدة
Hide(adminId, reason)
إخفاء تقييم مخالف
العلاقات (Relations)
Association: Review 1:1 Booking.
Association: Review M:1 Customer و Technician.
4.21 WarrantyRequest — طلب الضمان
التعريف (Definition): طلب إصلاح مجاني لنفس العطل على بند إصلاح محدد في الفاتورة خلال 7 أيام من إتمام الخدمة (REQ-6.1, 6.2). عطل مختلف يبقى حجز جديد بتكلفة جديدة.
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
InvoiceItemId
int
FK → InvoiceItem: بند الإصلاح اللي رجعت مشكلته (ومنه نوصل للحجز الأصلي)
CustomerId
int
FK
Description
string
وصف رجوع المشكلة
Status
WarrantyStatus
Pending / Approved / Rejected / Completed
DecisionNote
string?
ملاحظة القرار
FollowUpBookingId
int?
حجز الزيارة المجانية
RequestedAt
DateTime
التاريخ
السلوك (Behaviors)
الميثود
الوظيفة
IsEligible(now)
داخل 7 أيام من CompletedAt للحجز صاحب البند، ونفس المشكلة المرتبطة بالبند؟
Approve() / Reject(reason)
القرار
ScheduleFreeVisit()
إنشاء حجز متابعة بدون رسوم كشف
العلاقات (Relations)
Association: M:1 InvoiceItem (البند الأصلي، ومنه Booking الأصلي).
Association: 1:1 Booking (المتابعة).
4.22 Complaint — الشكوى
التعريف (Definition): شكوى العميل على جودة الخدمة أو سلوك الفني. الشكوى الخطيرة بتوقف حساب الصنايعي تلقائياً لحد مراجعة الأدمن (REQ-8.5). العميل بيكتب الشكوى بس، والأدمن هو اللي بيقرر الحل منفرداً (REQ-6.4).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
BookingId
int
FK
CustomerId
int
FK
TechnicianId
int
FK
ComplaintType
string
نوع الشكوى
Details
string
التفاصيل
AttachmentUrls
string[]
صور أو مستندات
ContactPhone
string
رقم المتابعة
AdminResolution
ResolutionType?
قرار الأدمن: FreeReplacementVisit / Refund / SupervisorInspection (فاضي لحد ما يقرر)
Severity
Severity
Normal / Severe
Status
ComplaintStatus
Open / UnderReview / Resolved / Rejected
AdminNotes
string?
ملاحظات الأدمن
CreatedAt
DateTime
وقت تقديم الشكوى
ResolvedAt
DateTime?
وقت الحل
السلوك (Behaviors)
الميثود
الوظيفة
MarkSevere()
تصنيف خطيرة وتشغيل الإيقاف التلقائي
Resolve(resolution, notes)
الأدمن يحدد الحل منفرداً ويسجل ملاحظاته
Reject(reason)
رفض
العلاقات (Relations)
Association: Complaint M:1 Booking و Customer و Technician.
4.23 Violation — مخالفة الصنايعي
التعريف (Definition): مخالفة مسجلة على الصنايعي، حالياً الإلغاء المتأخر فقط (REQ-5.11). 3 مخالفات في شهر بتوقف الحساب تلقائياً (REQ-5.12).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
TechnicianId
int
FK
BookingId
int
FK
ViolationType
ViolationType
LateCancellation
OccurredAt
DateTime
وقت المخالفة
السلوك (Behaviors)
الميثود
الوظيفة
CountInLastMonth(techId) (static)
عدد المخالفات في آخر 30 يوم
العلاقات (Relations)
Composition: يتبع Technician واحد.
4.24 OtpVerification — رمز التحقق OTP
التعريف (Definition): رمز تحقق مؤقت بيتبعت على الإيميل عند التسجيل (عميل أو صنايعي)، وكمان عند استعادة كلمة المرور (REQ-1.7). الحساب مابيتفعلش غير بعد إدخال الرمز الصح (REQ-1.5). مدة الصلاحية وعدد المحاولات لسه متحددوش (TBD-07).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
UserId
int
FK
Email
string
الإيميل اللي اتبعتله الرمز
Purpose
OtpPurpose
Registration / PasswordReset
CodeHash
string
الرمز مخزّن مشفّر مش نص
CreatedAt
DateTime
وقت الإرسال
ExpiresAt
DateTime?
وقت انتهاء الصلاحية
FailedAttempts
int
عدد المحاولات الغلط
IsUsed
bool
اتستخدم؟
السلوك (Behaviors)
الميثود
الوظيفة
Generate()
توليد رمز جديد وإرساله عبر IEmailService
Verify(code)
التحقق من الرمز وتفعيل الإيميل (أو السماح بتعيين كلمة مرور جديدة)
IsExpired(now)
انتهت الصلاحية؟
CanResend()
مسموح إعادة الإرسال؟
العلاقات (Relations)
Composition: يتبع User واحد.
4.25 Notification — الإشعار
التعريف (Definition): إشعار داخل الموقع فقط (In-app) لتغير حالة الحجز أو الدفع. مفيش إيميل للإشعارات في الإصدار ده؛ الإيميل الوحيد هو رمز الـ OTP ورسالة استعادة كلمة المرور (بند 3.4).
الخصائص (Attributes)
الاسم
النوع
الوصف
Id
int
PK
UserId
int
FK
Title / Message
string
النص
NotificationType
string
نوع الإشعار
RelatedBookingId
int?
الحجز المرتبط
IsRead
bool
اتقرأ؟
CreatedAt
DateTime
الوقت
السلوك (Behaviors)
الميثود
الوظيفة
MarkAsRead()
تعليم كمقروء
العلاقات (Relations)
Composition: يتبع User واحد.
5. طبقة الخدمات (Service Layer)
الكلاسات دي مش بتمثل جداول في الداتابيز، لكنها اللي بتنفّذ قواعد العمل وبتنادي على بعض. فصل المنطق ده عن الـ Entities بيخلي الكود أسهل في الصيانة (NFR-16).
الكلاس
المسؤولية
بينادي على
AuthService
يسجل الحسابات ويفعّلها بعد التحقق من OTP، ويعالج استعادة كلمة المرور
OtpService
OtpService
يولّد رمز OTP (تسجيل أو استعادة كلمة مرور) ويتحقق منه
IEmailService
BookingService
يدير دورة حياة الحجز ويقفل الموعد مؤقتاً (Soft Lock) أثناء الدفع
PaymentService, CancellationPolicy, TechnicianStandingService, NotificationService, IAiImageAnalyzer
PaymentService
يحصّل مبلغ التأكيد والتكلفة الإضافية والمتبقي وينفذ الاسترداد
IPaymentGateway, LedgerService
CancellationPolicy
يحسب الاسترداد والخصم وتقسيمه (Strategy)
لا يستدعي أحد، منطق حسابي فقط
InvoiceService
يصدر الفاتورة ويحسب العمولة والصافي، ويعالج التكلفة الإضافية
PaymentService, WalletService, NotificationService, CommissionSetting
WalletService
يضيف المستحقات ويدير طلبات السحب
LedgerService
TechnicianStandingService
يسجل المخالفات ويقرر الإيقاف التلقائي
NotificationService
NotificationService
يبعت الإشعارات داخل الموقع
Notification
LedgerService
يكتب في سجل المعاملات المالية (إضافة فقط)
FinancialTransaction
IPaymentGateway
Interface لبوابة الدفع الخارجية (TBD-02): Charge و Refund
بوابة خارجية
IAiImageAnalyzer
Interface لتحليل الصور (TBD-04)
API خارجي
IEmailService
Interface لخدمة الإيميل لإرسال الـ OTP ورسائل استعادة كلمة المرور (TBD-07)
مزود إيميل خارجي
6. سيناريوهات التفاعل (Classes Call Each Other)
6.0 التسجيل والتحقق من الإيميل
1. المستخدم (عميل أو صنايعي) يبعت بياناته فيستدعي AuthService.Register().
2. AuthService ينادي OtpService.Generate() اللي يولّد الرمز ويخزنه مشفّراً في OtpVerification.
3. OtpService ينادي IEmailService.Send() لإرسال الرمز على الإيميل.
4. المستخدم يدخل الرمز فيتنادى OtpService.Verify(): لو صح يبقى IsEmailVerified = true ويتفعل الحساب، ولو غلط يزيد FailedAttempts.
5. الصنايعي بعد كده يفضل Pending لحد ما الأدمن يوثّقه (REQ-1.3).
6.1 إرسال طلب حجز
1. Customer يختار موعد متاح ويبعت الطلب فيستدعي BookingService.CreateBooking()، واللي يقفل الموعد مؤقتاً 10 دقايق (Soft Lock، REQ-3.5).
2. لو فيه صور: IAiImageAnalyzer.Analyze() يقترح التخصص (اختياري).
3. PaymentService.ChargeDeposit() تنادي IPaymentGateway.Charge() بمبلغ يساوي Service.InspectionFee (سعر الكشف الموحد للتخصص).
4. لو الدفع نجح: LedgerService.Record()، ويتحفظ Booking بحالة Pending، وNotificationService.Notify(technician)، ويتفك القفل المؤقت.
5. لو الدفع فشل أو انتهت مدة القفل (10 دقايق): مفيش حفظ ولا إرسال للصنايعي، وتظهر رسالة واضحة ويتفك القفل فوراً (REQ-3.5, 5.3, 5.13).
6.2 إلغاء الحجز
1. BookingService.Cancel(by, reason) تنادي CancellationPolicy.CalculateRefund().
2. لو العميل ألغى قبل 24 ساعة: استرداد كامل. لو أقل من 24 ساعة: يتخصم 50% من العربون، والباقي يرجع للعميل، والمخصوم يتقسم نص للصنايعي ونص للمنصة (REQ-5.8, 5.9).
3. لو الصنايعي هو اللي ألغى: استرداد كامل دايماً (REQ-5.10)، ولو الإلغاء أقل من 24 ساعة يتنادى TechnicianStandingService.RecordLateCancellation() (REQ-5.11).
4. TechnicianStandingService يشوف عدد المخالفات في الشهر، ولو وصل 3 يوقف الحساب تلقائياً (REQ-5.12).
5. PaymentService.Refund() ينفذ الاسترداد، وWalletService.Credit() يضيف حصة الصنايعي، وLedgerService يسجل كل حركة، وNotificationService يبلغ الطرفين.
6.3 الفاتورة والتسوية المالية
1. Technician يبعت البنود فيستدعي InvoiceService.IssueInvoice().
2. الخدمة تحسب: الإجمالي، المتبقي = الإجمالي − مبلغ التأكيد − التكاليف الإضافية اللي اتدفعت، العمولة = النسبة الحالية من CommissionSetting × الإجمالي، والصافي للصنايعي.
3. Customer يدفع المتبقي: PaymentService.ChargeBalance() ← IPaymentGateway.Charge().
4. بعد نجاح الدفع: Invoice.MarkPaid()، وBooking.Complete()، وWalletService.Credit(NetToTechnician).
5. LedgerService يسجل الدفعة والعمولة والمستحق، وتبدأ مدة الضمان (7 أيام) من CompletedAt.
6.4 التكلفة الإضافية
1. Technician يكتشف عطل إضافي فيستدعي RequestExtraCost()، والعميل يوصله إشعار.
2. لو Customer وافق: ApproveExtraCost() ← PaymentService.ChargeExtraCost() ← IPaymentGateway.Charge() فوراً (REQ-4.6).
3. لو الدفع نجح: ExtraCostRequest.MarkPaid()، وLedgerService.Record(ExtraCostPayment)، ويبدأ الإصلاح الإضافي. الإصلاح الإضافي مايبدأش قبل نجاح الدفع.
4. لو Customer رفض: مفيش تنفيذ ولا تكلفة. والتكلفة المدفوعة بتتضاف كبند ExtraCost في الفاتورة النهائية وتتخصم من المتبقي.
6.5 استعادة كلمة المرور
1. المستخدم يدخل إيميله فيستدعي AuthService.ForgotPassword() (REQ-1.7).
2. AuthService ينادي OtpService.Generate(Purpose = PasswordReset) ← IEmailService.Send().
3. المستخدم يدخل الرمز وكلمة المرور الجديدة فيتنادى AuthService.ResetPassword(): لو الرمز صح يتغير PasswordHash.
6.6 طلب ضمان
1. Customer يختار بند إصلاح من فاتورة حجز Completed فيستدعي RequestWarranty(invoiceItemId, desc) (REQ-6.1).
2. WarrantyRequest.IsEligible() يتأكد إننا لسه جوه 7 أيام من CompletedAt للحجز صاحب البند.
3. لو اتوافق: ScheduleFreeVisit() ينشئ حجز متابعة من غير رسوم كشف (REQ-6.2).
7. القرارات المعتمدة (SRS v2.4)
أثناء مطابقة الـ SRS بشاشات Stitch ظهرت فروق، وتم حسمها كالتالي، وتم تعديل الـ SRS (إصدار 2.4) وهذا المستند بناءً عليها:
#
البند
القرار المعتمد
المرجع في SRS
1
لحظة Completed
بعد نجاح سداد المتبقي فقط، والضمان يبدأ منها
REQ-4.2, REQ-6.1
2
OTP
داخل نطاق V1.0 عند التسجيل (عميل وصنايعي) عبر الإيميل، وكمان استعادة كلمة المرور عبر الإيميل
REQ-1.5, 1.6, 1.7, TBD-07
3
شهادة الميلاد (ومستندات الهوية)
اتشالت، ومستندات الصنايعي: صورة شخصية + بطاقة الرقم القومي
REQ-1.2, 1.4, 6.4
4
إيميل العميل والصنايعي
إجباري للاتنين
REQ-1.1, 1.2
5
موعد الحجز
يوم + فترة: صباحية 10 ص–1 م، بعد الظهر 2–5 م، مسائية 6–9 م
REQ-3.1
6
حلول الشكوى
العميل يكتب الشكوى بس، والأدمن يقرر الحل منفرداً (من غير خيارات من العميل)
REQ-6.4
7
التكلفة الإضافية
الصنايعي يطلب، والعميل يوافق ويدفع فوراً قبل التنفيذ
REQ-4.5, 4.6
8
سعر الكشف
سعر موحد وإلزامي لكل تخصص، الأدمن بيحدده والصنايعي مابيغيّرهوش (TBD-08 اتحسم)
REQ-2.2, 8.6
9
اسم المنصة
San3ty (صنعتي)
TBD-01
10
قفل الموعد المؤقت
10 دقايق من الوصول لشاشة الدفع (Soft Lock) لمنع الحجز المزدوج
REQ-3.5
11
الضمان
مربوط ببند إصلاح محدد في الفاتورة مش بالحجز كله
REQ-6.1
12
تخصص الصنايعي
تخصص واحد (ServiceId) بدل M:M، قرار تصميم في هذا المستند
التصميم
13
الفهرسة (Indexing)
ملاحظة تقنية في بند 8، مش في الـ SRS
NFR-01, 02
ما زال مفتوحاً
مزود الإيميل ومدة صلاحية الـ OTP وعدد المحاولات (TBD-07).
بوابة الدفع (TBD-02) وواجهة الـ AI (TBD-04) وحد السحب الأدنى (TBD-03).
ملاحظة: شاشة طلب الحجز (_3) صورتها تالفة في ملف Stitch، فحقولها اتقرت من الكود مباشرة.
ملاحظة: شاشات Stitch اتعملت قبل قرارات v2.4 (الإيميل، السعر الموحد، الدفع الفوري للتكلفة الإضافية)، فهتتحدّث في مرحلة الـ UI/UX.
8. ملاحظات تقنية: الفهرسة (Database Indexing)
الفهرس زي فهرس الكتاب: بيخلي قاعدة البيانات توصل للصف المطلوب بسرعة من غير ما تقلب الجدول كله. ده تفصيل تقني من غير أي تأثير على قواعد العمل أو الشاشات، والغرض منه تحقيق NFR-01 (زمن الاستجابة) و NFR-02 (عدد المستخدمين المتزامنين).
Unique Index على User.PhoneNumber: يمنع تكرار الرقم ويسرّع البحث.
Unique Index على User.Email (مقترح، محتاج موافقة): لأن الإيميل إجباري ومستخدم في OTP واستعادة كلمة المرور.
Non-Clustered Index على Booking.Status (فلترة الحجوزات بالحالة).
Non-Clustered Index على Booking.PreferredDate (البحث بالتاريخ).
Non-Clustered Index على Technician.ServiceId (البحث عن صنايعية التخصص).
EF Core: builder.Entity<User>().HasIndex(u => u.PhoneNumber).IsUnique();  builder.Entity<Booking>().HasIndex(b => b.Status);
