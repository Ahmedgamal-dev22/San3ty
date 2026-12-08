const pptxgen = require('pptxgenjs');

const pres = new pptxgen();
pres.layout = 'LAYOUT_16x9';
pres.author = 'San3ty Engineering Team';
pres.company = 'DEPI';
pres.title = 'San3ty Platform Presentation';

// Warm Paper Cream & Navy Palette
const CREAM_BG = 'F8F7F3';
const CARD_BG = 'FFFFFF';
const NAVY_TEXT = '0F1E36';
const SECONDARY_TEXT = '334155';
const MUTED_TEXT = '64748B';
const ORANGE = 'E65100';
const ORANGE_LIGHT = 'FFF3E0';
const BORDER_SUBTLE = 'E2E8F0';
const PALE_BLUE = 'EBF3FA';

function addHeader(slide, kicker, headline, subline) {
    // Kicker
    slide.addText(kicker, {
        x: 0.9, y: 0.5, w: 11.5, h: 0.35,
        fontSize: 13, color: ORANGE, bold: true, fontFace: 'Calibri'
    });
    // Headline
    slide.addText(headline, {
        x: 0.9, y: 0.85, w: 11.5, h: 0.6,
        fontSize: 24, color: NAVY_TEXT, bold: true, fontFace: 'Calibri'
    });
    // Subline
    slide.addText(subline, {
        x: 0.9, y: 1.45, w: 11.5, h: 0.45,
        fontSize: 15, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });
}

function addTakeaway(slide, text) {
    slide.addShape(pres.shapes.LINE, {
        x: 0.9, y: 6.6, w: 11.5, h: 0,
        line: { color: ORANGE, width: 2 }
    });
    slide.addText(text, {
        x: 0.9, y: 6.7, w: 11.5, h: 0.5,
        fontSize: 14, color: NAVY_TEXT, bold: true, fontFace: 'Calibri'
    });
}

function createCard(slide, x, y, w, h, bg = CARD_BG) {
    slide.addShape(pres.shapes.ROUNDED_RECTANGLE, {
        x, y, w, h,
        rectRadius: 0.15,
        fill: { color: bg },
        line: { color: BORDER_SUBTLE, width: 1 },
        shadow: { type: 'outer', color: '0F1E36', blur: 6, offset: 2, angle: 90, opacity: 0.05 }
    });
    slide.addShape(pres.shapes.RECTANGLE, {
        x: x + 0.05, y, w: w - 0.1, h: 0.06,
        fill: { color: ORANGE },
        line: { color: ORANGE }
    });
}

// ==========================================
// SLIDE 1: Cover Slide
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    slide.addText("Digital Egypt Pioneers Initiative (DEPI) · Graduation Project 2026", {
        x: 0.9, y: 0.5, w: 6.5, h: 0.4,
        fontSize: 12, color: ORANGE, bold: true, fontFace: 'Calibri'
    });
    slide.addText("ASP.NET CORE 8 MVC · CLEAN ARCHITECTURE", {
        x: 7.5, y: 0.5, w: 4.8, h: 0.4,
        fontSize: 12, color: ORANGE, bold: true, align: 'right', fontFace: 'Consolas'
    });
    slide.addShape(pres.shapes.LINE, {
        x: 0.9, y: 0.95, w: 11.5, h: 0,
        line: { color: BORDER_SUBTLE, width: 1.5 }
    });

    createCard(slide, 0.9, 1.4, 3.2, 4.4);
    slide.addImage({
        path: 'D:/Ahmed Gamal/ProjectSan3ty/documentation/assets/san3ty_logo.jpg',
        x: 1.1, y: 1.8, w: 2.8, h: 3.4
    });

    slide.addText("San3ty Platform", {
        x: 4.4, y: 1.4, w: 8.0, h: 0.9,
        fontSize: 38, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText('"Selling Trust and Accountability Before Craftsmanship"', {
        x: 4.4, y: 2.3, w: 8.0, h: 0.55,
        fontSize: 20, bold: true, color: ORANGE, fontFace: 'Calibri'
    });
    slide.addText("A Managed Digital Ecosystem for Home Maintenance Services in Egypt — Powered by Software Governance and Guaranteed Accountability.", {
        x: 4.4, y: 2.9, w: 8.0, h: 0.9,
        fontSize: 16, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    const pills = ["Stripe Zero-Trust", "Haversine GPS · 25KM", "7-Day Warranty"];
    pills.forEach((p, idx) => {
        slide.addShape(pres.shapes.ROUNDED_RECTANGLE, {
            x: 4.4 + (idx * 2.5), y: 4.2, w: 2.3, h: 0.45,
            rectRadius: 0.1, fill: { color: CARD_BG }, line: { color: BORDER_SUBTLE }
        });
        slide.addText(p, {
            x: 4.4 + (idx * 2.5), y: 4.2, w: 2.3, h: 0.45,
            fontSize: 12, color: NAVY_TEXT, bold: true, align: 'center', fontFace: 'Calibri'
        });
    });

    slide.addShape(pres.shapes.LINE, {
        x: 0.9, y: 6.4, w: 11.5, h: 0,
        line: { color: BORDER_SUBTLE, width: 1.5 }
    });
    slide.addText("Supervised By: Eng. Abdelrahman Shaaban", {
        x: 0.9, y: 6.55, w: 4.5, h: 0.4,
        fontSize: 13, color: SECONDARY_TEXT, bold: true, fontFace: 'Calibri'
    });
    slide.addText("Team: Salma Mahmoud · Ahmed Gamal · Mahmoud Abdelkader · Arwa Mahmoud · Mariam Ayman · Shahd El-Shazly", {
        x: 4.5, y: 6.55, w: 7.9, h: 0.4,
        fontSize: 12, color: SECONDARY_TEXT, align: 'right', fontFace: 'Calibri'
    });
}

// ==========================================
// SLIDE 2: Problem Statement
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 1 · Problem & Opportunity",
        "Why is Home Maintenance in Egypt Painful? The 4 Chronic Crises",
        "A multi-billion pound market running entirely on cash, informal recommendations, and zero accountability."
    );

    const cards = [
        { title: "Random Search", tag: "Unverified Quality", body: "When home fixtures break, homeowners rely on informal word-of-mouth without verified criteria for technician competence or punctuality." },
        { title: "Stranger at Home", tag: "Zero Security", body: "Homeowners admit complete strangers into their households without identity verification, background screening, or behavioral guarantees." },
        { title: "Arbitrary Pricing", tag: "Price Gouging", body: "No standardized labor fees or declared inspection rates; customers face sudden cash surprises and unreceipted spare parts mid-service." },
        { title: "Zero Warranty", tag: "No Accountability", body: "If a malfunction recurs the next day, technicians vanish with zero legal warranty, formal recourse, or structured customer dispute resolution." }
    ];

    cards.forEach((c, idx) => {
        let x = 0.9 + (idx * 2.95);
        createCard(slide, x, 2.1, 2.75, 4.2);
        slide.addText(c.title, {
            x: x + 0.2, y: 2.3, w: 2.35, h: 0.5,
            fontSize: 18, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(c.body, {
            x: x + 0.2, y: 2.9, w: 2.35, h: 2.5,
            fontSize: 14, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
        slide.addShape(pres.shapes.ROUNDED_RECTANGLE, {
            x: x + 0.2, y: 5.6, w: 2.35, h: 0.35,
            rectRadius: 0.08, fill: { color: ORANGE_LIGHT }, line: { color: ORANGE }
        });
        slide.addText(c.tag, {
            x: x + 0.2, y: 5.6, w: 2.35, h: 0.35,
            fontSize: 11, bold: true, color: ORANGE, align: 'center', fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "The market operates entirely on unverified cash transactions with zero accountability... This is the critical vacuum San3ty solves.");
}

// ==========================================
// SLIDE 3: The Solution & 3-User Value
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 1 · The Core Concept",
        "A Managed Marketplace — Not Just a Contact Directory",
        "Complete lifecycle governance creating mutual, enforceable value for Customers, Technicians, and the Platform."
    );

    const pillars = [
        {
            role: "The Customer", sub: "Service Seeker", tag: "Safety & Trust",
            bullets: [
                "National ID and qualification-verified technicians.",
                "Standardized upfront 150 EGP inspection fee.",
                "Transparent itemized digital invoice with zero surprises.",
                "Mandatory official 7-day warranty on completed repairs."
            ]
        },
        {
            role: "The Technician", sub: "Service Provider", tag: "Guaranteed Revenue",
            bullets: [
                "Zero customer acquisition marketing costs.",
                "Elimination of fake bookings via upfront 150 EGP deposit.",
                "50% late cancellation compensation for technician time.",
                "Automated digital schedule & seamless earnings wallet."
            ]
        },
        {
            role: "The Platform", sub: "Governance & Scale", tag: "Monetization & Retention",
            bullets: [
                "15% commission on labor only (0% on parts).",
                "150 EGP deposit guaranteeing customer commitment.",
                "Architectural dispute resolution and service mediation.",
                "Sustainable expansion anchored on trust and repeat orders."
            ]
        }
    ];

    pillars.forEach((p, idx) => {
        let x = 0.9 + (idx * 3.95);
        createCard(slide, x, 2.1, 3.75, 4.2);
        slide.addText(p.role, {
            x: x + 0.25, y: 2.3, w: 2.2, h: 0.45,
            fontSize: 20, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(p.sub, {
            x: x + 2.0, y: 2.3, w: 1.5, h: 0.45,
            fontSize: 12, color: ORANGE, bold: true, align: 'right', fontFace: 'Calibri'
        });
        let bulletText = p.bullets.map(b => "• " + b).join("\n\n");
        slide.addText(bulletText, {
            x: x + 0.25, y: 2.85, w: 3.25, h: 2.6,
            fontSize: 13, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
        slide.addShape(pres.shapes.ROUNDED_RECTANGLE, {
            x: x + 0.25, y: 5.6, w: 3.25, h: 0.35,
            rectRadius: 0.08, fill: { color: ORANGE_LIGHT }, line: { color: ORANGE }
        });
        slide.addText(p.tag, {
            x: x + 0.25, y: 5.6, w: 3.25, h: 0.35,
            fontSize: 12, bold: true, color: ORANGE, align: 'center', fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "Every participant is economically incentivized to remain on-platform because rights and revenues are strictly enforced by software code.");
}

// ==========================================
// SLIDE 4: 5 Guarded Stations
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 2 · The Integrated Solution",
        "Five Structured Stations — Each Backed by a Software Guard",
        "A strict architectural state machine preventing state-jumping to guarantee total operational integrity."
    );

    const steps = [
        { num: "1", title: "Diagnose Fault", body: "Customer describes the issue or selects a category; system suggests preliminary diagnosis and pricing ranges.", tag: "Diagnostic Guide" },
        { num: "2", title: "Pay Deposit", body: "Server validates GPS distance (< 25 km); customer deposits 150 EGP via Stripe to lock the calendar booking.", tag: "GPS + Stripe" },
        { num: "3", title: "Start Execution", body: "\"Start Job\" action is strictly locked for the technician and cannot be triggered until deposit is confirmed.", tag: "Execution Lock" },
        { num: "4", title: "Approve Invoice", body: "Any extra spare parts require explicit digital customer approval and payment authorization prior to installation.", tag: "Itemized Billing" },
        { num: "5", title: "Warranty & Payout", body: "7-day warranty is activated on settlement; technician net earnings (85%) are released directly to their digital wallet.", tag: "Warranty + Wallet" }
    ];

    steps.forEach((s, idx) => {
        let x = 0.9 + (idx * 2.35);
        createCard(slide, x, 2.1, 2.2, 4.2);
        slide.addShape(pres.shapes.OVAL, {
            x: x + 0.2, y: 2.3, w: 0.45, h: 0.45,
            fill: { color: ORANGE }, line: { color: ORANGE }
        });
        slide.addText(s.num, {
            x: x + 0.2, y: 2.3, w: 0.45, h: 0.45,
            fontSize: 14, color: 'FFFFFF', bold: true, align: 'center', fontFace: 'Calibri'
        });
        slide.addText(s.title, {
            x: x + 0.15, y: 2.85, w: 1.9, h: 0.45,
            fontSize: 16, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(s.body, {
            x: x + 0.15, y: 3.35, w: 1.9, h: 2.1,
            fontSize: 12.5, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
        slide.addShape(pres.shapes.ROUNDED_RECTANGLE, {
            x: x + 0.15, y: 5.6, w: 1.9, h: 0.35,
            rectRadius: 0.08, fill: { color: ORANGE_LIGHT }, line: { color: ORANGE }
        });
        slide.addText(s.tag, {
            x: x + 0.15, y: 5.6, w: 1.9, h: 0.35,
            fontSize: 11, bold: true, color: ORANGE, align: 'center', fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "Each station is guarded by software logic: skipping preceding steps is physically impossible, ensuring zero execution error.");
}

// ==========================================
// SLIDE 5: Unit Economics
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 3 · Financial Model & Economics",
        "Unit Economics: Revenue Model of a Typical Plumbing Order",
        "Real case study: 500 EGP Labor + 150 EGP Spare Part = 650 EGP Gross Invoice."
    );

    const stats = [
        { num: "150", label: "Upfront Deposit (EGP)", desc: "Paid via Stripe at booking; 100% deducted from the final invoice.", color: ORANGE },
        { num: "500", label: "Remaining Due (EGP)", desc: "Settled by customer upon job completion after reviewing invoice.", color: NAVY_TEXT },
        { num: "575", label: "Technician Share (EGP)", desc: "85% of labor (425 EGP) + 100% of parts cost (150 EGP).", color: ORANGE },
        { num: "75", label: "Platform Share (EGP)", desc: "15% fee on labor only (0% taken from parts or inspection fee).", color: NAVY_TEXT }
    ];

    stats.forEach((st, idx) => {
        let x = 0.9 + (idx * 2.95);
        createCard(slide, x, 2.1, 2.75, 2.5);
        slide.addText(st.num, {
            x: x + 0.2, y: 2.3, w: 2.35, h: 0.7,
            fontSize: 34, bold: true, color: st.color, align: 'center', fontFace: 'Consolas'
        });
        slide.addText(st.label, {
            x: x + 0.2, y: 3.0, w: 2.35, h: 0.4,
            fontSize: 14, bold: true, color: NAVY_TEXT, align: 'center', fontFace: 'Calibri'
        });
        slide.addText(st.desc, {
            x: x + 0.2, y: 3.45, w: 2.35, h: 0.95,
            fontSize: 12, color: SECONDARY_TEXT, align: 'center', fontFace: 'Calibri'
        });
    });

    createCard(slide, 0.9, 4.8, 5.65, 1.6);
    slide.addText("Late Cancellation Policy", {
        x: 1.1, y: 4.95, w: 5.25, h: 0.35,
        fontSize: 16, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("Cancellation within 3 hours of appointment = 50% of deposit (75 EGP) automatically transferred to technician for travel compensation.", {
        x: 1.1, y: 5.35, w: 5.25, h: 0.85,
        fontSize: 13, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    createCard(slide, 6.75, 4.8, 5.65, 1.6);
    slide.addText("Target Financial Projection", {
        x: 6.95, y: 4.95, w: 5.25, h: 0.35,
        fontSize: 16, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("1,000 completed monthly visits ≈ 75,000 EGP net commission revenue on a zero-overhead self-collecting model.", {
        x: 6.95, y: 5.35, w: 5.25, h: 0.85,
        fontSize: 13, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    addTakeaway(slide, "Transparent disclosure: This projection is a volume-based target model, not current revenue — platform commission applies strictly to labor fees.");
}

// ==========================================
// SLIDE 6: Clean Architecture in .NET 8
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 4 · Software Engineering Architecture",
        "Clean Architecture: 4 Strictly Decoupled Layers",
        "Rigorous separation of concerns ensuring testability, maintainability, and effortless horizontal scaling."
    );

    const layers = [
        { num: "01", name: "Presentation · UI & Authentication", desc: "ASP.NET Core 8 MVC Controllers + Razor Views · Identity Cookie Auth with 7-Day Sliding Expiration · FluentValidation + AutoMapper." },
        { num: "02", name: "Application · Business Logic & Services", desc: "21 Interfaces + ViewModels + DTOs + Validators — Orchestrates use cases without direct dependencies on database or UI." },
        { num: "03", name: "Domain · Core (Zero External Dependencies)", desc: "Zero dependencies: 25 Entities + 24 Enums + Pure Policies — Enterprise rules fully protected from framework obsolescence.", bg: PALE_BLUE },
        { num: "04", name: "Infrastructure · Persistence & Integrations", desc: "EF Core 8 + SQL Server + Stripe Payments + SMTP Service — External services isolated behind interface contracts." }
    ];

    layers.forEach((l, idx) => {
        let y = 2.1 + (idx * 1.05);
        createCard(slide, 0.9, y, 7.8, 0.95, l.bg || CARD_BG);
        slide.addText(l.name, {
            x: 1.1, y: y + 0.1, w: 6.6, h: 0.35,
            fontSize: 14.5, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(l.num, {
            x: 7.7, y: y + 0.1, w: 0.8, h: 0.35,
            fontSize: 14.5, bold: true, color: ORANGE, fontFace: 'Consolas'
        });
        slide.addText(l.desc, {
            x: 1.1, y: y + 0.42, w: 7.4, h: 0.45,
            fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
    });

    createCard(slide, 9.0, 2.1, 3.4, 4.1);
    slide.addText("Actual Codebase Metrics", {
        x: 9.2, y: 2.3, w: 3.0, h: 0.4,
        fontSize: 16, bold: true, color: NAVY_TEXT, align: 'center', fontFace: 'Calibri'
    });

    const metrics = [
        { val: "25", label: "Entities", color: ORANGE },
        { val: "24", label: "Enums", color: NAVY_TEXT },
        { val: "21", label: "Interfaces", color: ORANGE }
    ];
    metrics.forEach((m, idx) => {
        let mx = 9.2 + (idx * 1.0);
        slide.addText(m.val, {
            x: mx, y: 2.8, w: 0.95, h: 0.5,
            fontSize: 24, bold: true, color: m.color, align: 'center', fontFace: 'Consolas'
        });
        slide.addText(m.label, {
            x: mx, y: 3.3, w: 0.95, h: 0.3,
            fontSize: 11, color: SECONDARY_TEXT, align: 'center', fontFace: 'Calibri'
        });
    });

    slide.addText("Core Principle:\nDomain rules remain completely agnostic to databases or external libraries, allowing isolated unit testing and clean long-term evolution.", {
        x: 9.2, y: 4.1, w: 3.0, h: 1.8,
        fontSize: 12.5, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    addTakeaway(slide, "57 automated unit tests validate core business policies and financial transactions completely independently of external runtimes.");
}

// ==========================================
// SLIDE 7: Booking State Machine
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 4 · Booking Security & Governance",
        "Execution Lock: Eliminating Disintermediation and Off-Platform Leakage",
        "Deterministic State Machine governance — every phase has strict preconditions with zero state jumping allowed."
    );

    createCard(slide, 0.9, 2.1, 11.5, 1.1);
    const flowStates = [
        { name: "Pending", sub: "Tech Review" },
        { name: "Accepted", sub: "Button Locked 🔒" },
        { name: "DepositPaid", sub: "Unlocked 🔓", active: true },
        { name: "InProgress", sub: "Active Service" },
        { name: "ExtraCost", sub: "Awaiting Client" },
        { name: "Completed", sub: "7-Day Warranty" }
    ];

    flowStates.forEach((fs, idx) => {
        let x = 1.1 + (idx * 1.85);
        slide.addText(fs.name, {
            x: x, y: 2.25, w: 1.5, h: 0.35,
            fontSize: 13, bold: true, color: fs.active ? ORANGE : NAVY_TEXT, align: 'center', fontFace: 'Calibri'
        });
        slide.addText(fs.sub, {
            x: x, y: 2.6, w: 1.5, h: 0.35,
            fontSize: 11, color: fs.active ? ORANGE : MUTED_TEXT, align: 'center', fontFace: 'Calibri'
        });
        if (idx < flowStates.length - 1) {
            slide.addText("→", {
                x: x + 1.45, y: 2.35, w: 0.35, h: 0.35,
                fontSize: 16, color: ORANGE, bold: true, align: 'center'
            });
        }
    });

    createCard(slide, 0.9, 3.4, 5.65, 2.9);
    slide.addText("The Market Vulnerability", {
        x: 1.1, y: 3.6, w: 5.25, h: 0.4,
        fontSize: 18, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("Technicians and customers typically negotiate over phone calls, subsequently canceling platform bookings to bypass commission fees. This results in lost platform revenue, customer forfeiture of warranty protections, and degrades apps into free phone directories.", {
        x: 1.1, y: 4.1, w: 5.25, h: 1.9,
        fontSize: 13.5, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    createCard(slide, 6.75, 3.4, 5.65, 2.9);
    slide.addText("Our Implemented Engineering Guard", {
        x: 6.95, y: 3.6, w: 5.25, h: 0.4,
        fontSize: 18, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("• \"Start Job\" button is programmatically disabled (grayed out) until deposit confirmation is written to the database.\n\n• Unforeseen repairs freeze the workflow in ExtraCostPending, preventing job closure without verified electronic customer approval.\n\n• State transition authorization enforced server-side inside Controllers, never merely hidden on the UI.", {
        x: 6.95, y: 4.1, w: 5.25, h: 1.9,
        fontSize: 13, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    addTakeaway(slide, "Deterministic governance: No state jumping is permitted, and every single financial transaction requires explicit client consent.");
}

// ==========================================
// SLIDE 8: Engineering Challenges
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 4 · Software Engineering Architecture",
        "Four Complex Engineering Challenges & How We Solved Them",
        "Architectural decisions that transformed difficult concurrency and business constraints into resilient system stability."
    );

    const challenges = [
        {
            num: "01", title: "Double Booking & Slot Collision",
            ch: "Multiple clients attempting to book the exact same technician slot simultaneously online.",
            sol: "Implemented a 10-minute Soft Lock on the schedule during Stripe checkout, releasing automatically upon expiration without requiring expensive distributed background worker nodes."
        },
        {
            num: "02", title: "Complex Multi-Party Accounting Rules",
            ch: "15% labor commission, late cancellation penalties, technician payouts, and spare parts reimbursement.",
            sol: "Encapsulated all financial logic in CancellationPolicy as pure domain policies, thoroughly validated via 57 unit tests without coupling to external frameworks."
        },
        {
            num: "03", title: "Volatile 3rd-Party Service Dependencies",
            ch: "Payment gateways, transactional email, and SMS providers subject to operational API deprecations.",
            sol: "Applied Dependency Inversion via contracts such as IStripePaymentService, allowing seamless swapping of payment or notification providers without touching core logic."
        },
        {
            num: "04", title: "6-Engineer Parallel Development Synergy",
            ch: "Aligning SRS v2.4 requirements across views while preventing blocking merge conflicts.",
            sol: "Structured the solution into 4 decoupled projects with pre-defined interface contracts, enabling all 6 engineers to build distinct modules completely in parallel."
        }
    ];

    challenges.forEach((c, idx) => {
        let x = 0.9 + ((idx % 2) * 5.85);
        let y = 2.1 + (Math.floor(idx / 2) * 2.1);
        createCard(slide, x, y, 5.65, 1.95);
        slide.addText(c.title, {
            x: x + 0.2, y: y + 0.15, w: 4.6, h: 0.35,
            fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(c.num, {
            x: x + 4.9, y: y + 0.15, w: 0.6, h: 0.35,
            fontSize: 15, bold: true, color: ORANGE, fontFace: 'Consolas'
        });
        slide.addText(`Challenge: ${c.ch}\nSolution: ${c.sol}`, {
            x: x + 0.2, y: y + 0.55, w: 5.25, h: 1.25,
            fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "Real software engineering excellence shines in solving complex business constraints through elegant, maintainable, and robust code.");
}

// ==========================================
// SLIDE 9: Secret Sauce: 5 Defensive Guards
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 4 · Booking Security & Financial Integrity",
        "The Secret Sauce: 5 Defensive Software Guards",
        "Transforming trust from empty verbal promises into automated, tamper-proof architectural safeguards."
    );

    const guards = [
        { num: "01", title: "Geolocation Guard", body: "Server-side Haversine GPS Formula computes physical distance (< 25 km), preventing fraudulent out-of-range bookings.", tag: "Haversine GPS Guard" },
        { num: "02", title: "Deposit Escrow Guard", body: "Locks booking deposit in an encrypted escrow state, applying programmatic cancellation policies (100% early refund, 50% late tech compensation).", tag: "Stripe Escrow Guard" },
        { num: "03", title: "Execution Lock Guard", body: "Programmatically forbids technician from starting work until deposit is captured and scheduled appointment window arrives.", tag: "State-Lock Guard" },
        { num: "04", title: "Extra-Cost Protocol", body: "A digital change-order protocol obligating the technician to obtain explicit on-screen customer approval before adding any invoice item.", tag: "Approval Guard" },
        { num: "05", title: "7-Day Warranty Hold", body: "Freezes technician earnings in their wallet as pending balance throughout the 7-day guarantee window, released automatically upon satisfaction.", tag: "Warranty Retention Guard" },
        { num: "★", title: "Commercial Value", body: "A protective firewall safeguarding platform margins, preventing disintermediation, and inspiring total customer trust in digital prepayments.", tag: "Protection & Retention", bg: PALE_BLUE }
    ];

    guards.forEach((g, idx) => {
        let x = 0.9 + ((idx % 3) * 3.95);
        let y = 2.1 + (Math.floor(idx / 3) * 2.1);
        createCard(slide, x, y, 3.75, 1.95, g.bg || CARD_BG);
        slide.addText(g.title, {
            x: x + 0.2, y: y + 0.15, w: 2.8, h: 0.35,
            fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(g.num, {
            x: x + 3.0, y: y + 0.15, w: 0.6, h: 0.35,
            fontSize: 15, bold: true, color: ORANGE, fontFace: 'Consolas'
        });
        slide.addText(g.body, {
            x: x + 0.2, y: y + 0.52, w: 3.35, h: 0.95,
            fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(g.tag, {
            x: x + 0.2, y: y + 1.5, w: 3.35, h: 0.3,
            fontSize: 10.5, color: ORANGE, bold: true, fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "Core strength: Transforming trust from verbal sentiment into strict, tamper-proof algorithms embedded in the core domain.");
}

// ==========================================
// SLIDE 10: Production Readiness & Screens
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 5 · Working Demonstration & Evidence",
        "From Booking to Settlement: Fully Operational Implementation",
        "Real system screenshots demonstrating complete end-to-end execution across all user journeys."
    );

    const screens = [
        { img: 'D:/Ahmed Gamal/ProjectSan3ty/documentation/assets/san3ty_screen_customer.png', title: "Customer Discovery Flow", desc: "Interactive search, specialty filtering, verified credentials, ratings review, and direct appointment scheduling." },
        { img: 'D:/Ahmed Gamal/ProjectSan3ty/documentation/assets/san3ty_screen_checkout.png', title: "Checkout · GPS & Stripe Gateway", desc: "Real-time GPS validation checking 25 km threshold and seamless 150 EGP deposit capture via Stripe integration." },
        { img: 'D:/Ahmed Gamal/ProjectSan3ty/documentation/assets/san3ty_screen_technician.png', title: "Technician Portal · Stepper", desc: "State-locked service stepper, itemized digital parts invoicing, and transparent financial wallet tracking." }
    ];

    screens.forEach((sc, idx) => {
        let x = 0.9 + (idx * 3.95);
        createCard(slide, x, 2.1, 3.75, 4.2);
        slide.addImage({
            path: sc.img,
            x: x + 0.15, y: 2.25, w: 3.45, h: 2.3
        });
        slide.addText(sc.title, {
            x: x + 0.15, y: 4.65, w: 3.45, h: 0.45,
            fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
        });
        slide.addText(sc.desc, {
            x: x + 0.15, y: 5.15, w: 3.45, h: 0.95,
            fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
        });
    });

    addTakeaway(slide, "Every step shown is fully coded and deployed — backed by complete business logic, validations, and real-time database transactions.");
}

// ==========================================
// SLIDE 11: Ready to Scale & Future AI Vision
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    addHeader(slide,
        "Section 5 · Scalability & Future Roadmap",
        "Built to Scale: Expanding Through APIs & Applied AI",
        "A clean architectural foundation designed for effortless horizontal scaling without core refactoring."
    );

    // Stat 1
    createCard(slide, 0.9, 2.1, 5.65, 1.95);
    slide.addText("57 / 57", {
        x: 1.1, y: 2.25, w: 2.5, h: 0.5,
        fontSize: 26, bold: true, color: ORANGE, fontFace: 'Consolas'
    });
    slide.addText("Automated Unit Tests", {
        x: 1.1, y: 2.75, w: 5.25, h: 0.35,
        fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("Comprehensive coverage for Stripe payment lifecycles, Haversine geolocation, state transitions, and cancellation refund formulas.", {
        x: 1.1, y: 3.15, w: 5.25, h: 0.75,
        fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    // Stat 2
    createCard(slide, 6.75, 2.1, 5.65, 1.95);
    slide.addText("4 Layers", {
        x: 6.95, y: 2.25, w: 2.5, h: 0.5,
        fontSize: 26, bold: true, color: NAVY_TEXT, fontFace: 'Consolas'
    });
    slide.addText("Fully Isolated Architecture", {
        x: 6.95, y: 2.75, w: 5.25, h: 0.35,
        fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("Internal business rules are completely encapsulated — Domain · Application · Infrastructure · Web, primed for external API consumers.", {
        x: 6.95, y: 3.15, w: 5.25, h: 0.75,
        fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    // AI Roadmap Card
    createCard(slide, 0.9, 4.25, 5.65, 2.2, PALE_BLUE);
    slide.addText("Next Phase: Applied AI Ecosystem", {
        x: 1.1, y: 4.4, w: 4.0, h: 0.35,
        fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("AI Roadmap", {
        x: 5.1, y: 4.4, w: 1.25, h: 0.3,
        fontSize: 10, bold: true, color: 'FFFFFF', align: 'center', fontFace: 'Calibri'
    });
    slide.addText("• Smart Computer Vision: Snap a defect photo; AI classifies fault and auto-routes to exact specialty.\n• Predictive Matching & Pricing: AI dispatching based on historical tech performance and job duration.\n• Proactive Maintenance Assistant: Conversational GenAI assistant for emergency troubleshooting.", {
        x: 1.1, y: 4.8, w: 5.25, h: 1.5,
        fontSize: 11.5, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    // Mobile & B2B Expansion Card
    createCard(slide, 6.75, 4.25, 5.65, 2.2);
    slide.addText("Cross-Platform Mobile & B2B Expansion", {
        x: 6.95, y: 4.4, w: 5.25, h: 0.35,
        fontSize: 15, bold: true, color: NAVY_TEXT, fontFace: 'Calibri'
    });
    slide.addText("• Mobile Applications (Flutter / .NET MAUI): Native technician and customer apps exposing existing Clean Architecture via RESTful Web APIs.\n\n• B2B Facility Contracts: Enterprise management portal for residential compounds and property management firms to manage hundreds of properties under unified SLAs.", {
        x: 6.95, y: 4.8, w: 5.25, h: 1.5,
        fontSize: 12, color: SECONDARY_TEXT, fontFace: 'Calibri'
    });

    addTakeaway(slide, "Clean Architecture enables seamless evolution: adding mobile apps, B2B modules, and AI models requires adding clients — never rewriting core business logic.");
}

// ==========================================
// SLIDE 12: Conclusion & Closing
// ==========================================
{
    let slide = pres.addSlide();
    slide.background = { color: CREAM_BG };

    slide.addText("DEPI FINAL DEFENSE · 2026", {
        x: 0.9, y: 1.2, w: 11.5, h: 0.4,
        fontSize: 15, color: ORANGE, bold: true, align: 'center', fontFace: 'Calibri'
    });
    slide.addText("Thank You for Your Time", {
        x: 0.9, y: 1.7, w: 11.5, h: 1.0,
        fontSize: 44, color: NAVY_TEXT, bold: true, align: 'center', fontFace: 'Calibri'
    });
    slide.addText('"Selling Trust and Accountability Before Craftsmanship"', {
        x: 0.9, y: 2.8, w: 11.5, h: 0.6,
        fontSize: 22, color: ORANGE, bold: true, align: 'center', fontFace: 'Calibri'
    });
    slide.addText("We Welcome Your Questions and Constructive Discussion", {
        x: 0.9, y: 3.45, w: 11.5, h: 0.5,
        fontSize: 18, color: SECONDARY_TEXT, align: 'center', fontFace: 'Calibri'
    });

    createCard(slide, 2.4, 4.3, 8.5, 1.4);
    slide.addText("SALMA · AHMED · MAHMOUD · ARWA · MARIAM · SHAHD", {
        x: 2.6, y: 4.5, w: 8.1, h: 0.45,
        fontSize: 18, bold: true, color: NAVY_TEXT, align: 'center', fontFace: 'Consolas'
    });
    slide.addText("Supervised by Eng. Abdelrahman Shaaban · Digital Egypt Pioneers Initiative (DEPI)", {
        x: 2.6, y: 5.0, w: 8.1, h: 0.4,
        fontSize: 14, color: MUTED_TEXT, align: 'center', fontFace: 'Calibri'
    });

    slide.addShape(pres.shapes.LINE, {
        x: 0.9, y: 6.5, w: 11.5, h: 0,
        line: { color: BORDER_SUBTLE, width: 1.5 }
    });
    slide.addText("San3ty Platform", {
        x: 0.9, y: 6.6, w: 3.5, h: 0.4,
        fontSize: 13, color: MUTED_TEXT, fontFace: 'Calibri'
    });
    slide.addText("Q&A Session · Open for Discussion", {
        x: 4.5, y: 6.6, w: 4.3, h: 0.4,
        fontSize: 13, color: ORANGE, bold: true, align: 'center', fontFace: 'Calibri'
    });
    slide.addText("DEPI Graduation Project 2026", {
        x: 8.9, y: 6.6, w: 3.5, h: 0.4,
        fontSize: 13, color: MUTED_TEXT, align: 'right', fontFace: 'Calibri'
    });
}

// Write the file
pres.writeFile({ fileName: 'D:/Ahmed Gamal/ProjectSan3ty/documentation/San3ty_Business_Presentation.pptx' })
    .then(fileName => {
        console.log(`Created file: ${fileName}`);
    })
    .catch(err => {
        console.error(err);
    });
