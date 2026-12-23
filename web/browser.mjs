import { chromium } from "playwright-core";
import { mkdir } from "node:fs/promises";
const browser = await chromium.launch({ channel: "msedge", headless: true });
try {
  const p = await browser.newPage({ viewport: { width: 1440, height: 960 } });
  p.on("pageerror", (e) => console.log(e.message));
  p.setDefaultTimeout(20000);
  await p.goto("http://localhost:5173");
  await p.getByText("Try Live Demo").click();
  await p.getByText("Stock Value", { exact: false }).first().waitFor();
  await p.waitForTimeout(1000);
  await mkdir("../docs", { recursive: true });
  await p.screenshot({ path: "../docs/dashboard.png" });
  await p.getByRole("link", { name: "Products" }).click();
  await p.getByRole("columnheader", { name: "Sku" }).waitFor();
  if (await p.getByText("+ New product").count())
    throw Error("viewer can create");
  await p.setViewportSize({ width: 390, height: 844 });
  await p.reload();
  await p.getByRole("columnheader", { name: "Sku" }).waitFor();
  console.log(
    "Mobile width",
    await p.evaluate(() => document.body.scrollWidth),
  );
  await p.screenshot({ path: "../docs/mobile.png" });
  await p.context().clearCookies();
  await p.reload();
  await p.getByText("Sign in").first().click();
  await p.getByLabel("Email", { exact: false }).fill("manager@stockflow.demo");
  await p
    .getByLabel("Password", { exact: false })
    .fill(process.env.DemoPassword);
  await p.getByRole("dialog").getByRole("button", { name: "Sign in" }).click();
  await p.getByText("Stock Value", { exact: false }).first().waitFor();
  await p.setViewportSize({width:1440,height:960});
  await p.getByLabel('Navigation').click();
  p.on('dialog', d=>d.accept());
  for (const [link,steps] of [['Purchase Orders',['Submit','Approve','Receive']],['Sales Orders',['Confirm','Cancel']]]) {
    await p.getByRole('link',{name:link,exact:true}).click();
    await p.getByText('+ New draft').click();
    const dialog=p.getByRole('dialog');
    await dialog.getByRole('combobox').first().click();
    await p.getByRole('option').first().click();
    await dialog.getByText('+ Add item').click();
    await dialog.getByRole('combobox').last().click();
    await p.getByRole('option').first().click();
    const response=p.waitForResponse(r=>r.request().method()==='POST');
    await dialog.getByText('Save').click();
    const result=await response;
    if(!result.ok())throw Error(await result.text());
    const number=(link.startsWith('Purchase')?'PO':'SO')+String((await result.json()).id).padStart(5,'0');
    for(const step of steps){
      await p.getByText(number,{exact:true}).click();
      await dialog.getByRole('button',{name:step,exact:true}).click();
      await dialog.waitFor({state:'hidden'});
    }
    console.log(link,'passed');
  }
  console.log("Browser passed");
} finally {
  await browser.close();
}
