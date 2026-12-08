const puppeteer = require('puppeteer-core');
const { PDFDocument } = require('pdf-lib');
const fs = require('fs');
const path = require('path');

(async () => {
    try {
        const edgePath = 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe';
        const browser = await puppeteer.launch({
            executablePath: edgePath,
            args: ['--no-sandbox', '--disable-setuid-sandbox', '--disable-gpu']
        });

        const page = await browser.newPage();
        // Exact 1440x810 viewport with deviceScaleFactor: 2 for ultra crisp visuals
        await page.setViewport({ width: 1440, height: 810, deviceScaleFactor: 2 });

        const htmlPath = path.resolve(__dirname, 'San3ty_Business_Presentation.html');
        const fileUrl = 'file:///' + htmlPath.replace(/\\/g, '/');

        await page.goto(fileUrl, { waitUntil: 'networkidle0' });

        const pdfDoc = await PDFDocument.create();

        for (let i = 1; i <= 12; i++) {
            await page.evaluate((idx) => {
                showSlide(idx);
                // hide nav controls during capture
                const nav = document.querySelector('.nav-controls');
                if (nav) nav.style.display = 'none';
            }, i);

            await new Promise(r => setTimeout(r, 150));

            const imgBuf = await page.screenshot({
                type: 'png'
            });

            // Save individual previews for verification
            if (i === 1) fs.writeFileSync(path.resolve(__dirname, 'preview_cover.png'), imgBuf);
            if (i === 2) fs.writeFileSync(path.resolve(__dirname, 'preview_inner_problem.png'), imgBuf);
            if (i === 4) fs.writeFileSync(path.resolve(__dirname, 'preview_inner_flow.png'), imgBuf);
            if (i === 11) fs.writeFileSync(path.resolve(__dirname, 'preview_inner_ai.png'), imgBuf);

            // Embed into PDF
            const img = await pdfDoc.embedPng(imgBuf);
            const pdfPage = pdfDoc.addPage([1440, 810]);
            pdfPage.drawImage(img, { x: 0, y: 0, width: 1440, height: 810 });

            console.log(`Rendered and embedded Slide ${i} / 12`);
        }

        const pdfBytes = await pdfDoc.save();
        fs.writeFileSync(path.resolve(__dirname, 'San3ty_Business_Presentation.pdf'), pdfBytes);
        console.log('Successfully written: San3ty_Business_Presentation.pdf');

        await browser.close();
        console.log('ALL EXPORTS FINISHED WITH 100% PRECISION!');
    } catch (err) {
        console.error('Export failed:', err);
        process.exit(1);
    }
})();
