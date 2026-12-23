import assert from 'node:assert/strict'
const base=process.env.API||'http://localhost:5077/api/v1/'
let token=''
async function call(url,body,status=200,method=body?'POST':'GET'){
 const r=await fetch(base+url,{method,headers:{'Content-Type':'application/json','X-StockFlow':'1',Authorization:'Bearer '+token},body:JSON.stringify(body)})
 const text=await r.text()
 assert.equal(r.status,status,url+' '+r.status+' '+(status===200?text.slice(0,150):''))
 return text?JSON.parse(text):null
}
async function sign(role){token=(await call('auth/login',{email:role+'@stockflow.demo',password:process.env.DemoPassword})).token}
await call('products',undefined,401)
await sign('staff')
await call('inventory/adjustments',{productId:1,quantity:1,reason:'test'},403)
await sign('admin')
assert.equal((await call('products?page=2&size=5')).items.length,5)
const sku='QA'+Date.now()
const input={name:'Test speaker',sku,categoryId:1,supplierId:1,cost:10,price:20,stock:1}
const {id,version}=await call('products',input)
await call('products',input,409)
await call('products/'+id,{...input,name:'Edited speaker',version},200,'PUT')
async function check(stock){const p=(await call('products?q='+sku)).items[0];assert.equal(p.stock,stock);assert.equal(p.name,'Edited speaker')}
const draft=quantity=>({partnerId:1,items:[{productId:id,quantity}]})
const po='purchase-orders/'+(await call('purchase-orders',draft(5))).id
for(const s of ['submit','approve'])await call(po+'/'+s,{})
await check(1)
await call(po+'/receive',{})
await call(po+'/receive',{},400)
await check(6)
const so='sales-orders/'+(await call('sales-orders',draft(4))).id
await call(so+'/confirm',{})
await call(so+'/confirm',{},400)
await check(2)
const over='sales-orders/'+(await call('sales-orders',draft(3))).id
await call(over+'/confirm',{},400)
await check(2)
await call(so+'/cancel',{})
await check(6)
await call('products/'+id,undefined,200,'DELETE')
assert.equal((await call('products?q='+sku)).items[0].active,false)
assert.ok((await call('dashboard/summary')).metrics.products>=50)
console.log('API workflow passed')
async function exchange(action,cookie,status){
 const response=await fetch(base+'auth/'+action,{method:'POST',headers:{'X-StockFlow':'1',Cookie:cookie}})
 assert.equal(response.status,status,action)
 return response.headers.get('set-cookie')?.split(';')[0]
}
const original=await exchange('demo','',200)
assert.ok(original)
const rotated=await exchange('refresh',original,200)
assert.ok(rotated&&original!==rotated)
await exchange('refresh',original,401)
await exchange('logout',rotated,204)
await exchange('refresh',rotated,401)
console.log('Refresh rotation and logout passed')
