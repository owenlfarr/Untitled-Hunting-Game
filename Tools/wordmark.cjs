// Source lettering for the menu and store. Run with Node and sharp from the project root.
const letters={
 T:[65,'M2 0H63L65 34L51 17H43L42 112L49 119H15L22 112V17H13L0 34Z'],
 A:[69,'M13 0H51L64 109L69 119H39L43 111L40 90H24L21 112L25 120H0L5 111L18 6ZM32 15L26 74H39Z'],
 M:[84,'M0 0H30L41 64L55 0H84L79 6V112L83 119H56L60 113V42L47 112L36 116L23 44V112L28 119H0L5 112V6Z'],
 L:[55,'M0 0H31L25 7V100H41L54 78L53 118H0L5 112V6Z'],
 N:[70,'M0 0H28L46 68V6L41 0H70L64 6V118H44L23 47V113L28 119H0L5 113V7Z'],
 H:[67,'M0 0H30L25 5V43L43 41V6L39 0H67L62 5L61 115L66 122L39 120L43 114V56L25 59L24 112L28 119L0 117L5 112L4 6Z'],
 U:[66,'M0 0H29L25 6V97L31 104H37L42 99V6L38 0H66L61 6V103L47 120L31 123L17 119L5 104V6Z'],
 S:[61,'M57 0L55 35L43 18L29 15L23 20V41L55 64L57 106L42 120L18 121L5 114L1 118L3 80L16 101L32 105L38 100L37 76L5 51L4 15L18 1L40 1L51 6Z'],
 R:[68,'M0 0H48L61 14L60 54L48 64L62 111L68 120L42 120L30 70L25 71L24 114L28 120L0 122L5 115V6ZM25 16V53L38 49L41 43V21L37 16Z'],
 I:[34,'M1 0H33L27 6L26 112L34 119H0L6 112L7 6Z'],
 D:[65,'M0 0H43L60 16L61 100L44 118L0 119L5 112V6ZM25 16V102L35 101L41 94V23L35 16Z'],
 G:[64,'M60 0L59 35L45 18L31 15L24 21V97L31 104L41 101V71L30 58H64L60 65L61 114L44 119L21 118L4 103V16L20 1L42 1L54 6Z'],
 E:[61,'M0 0H57L58 32L45 16H24V49H40L48 39L47 73L39 65H24V101L46 100L60 83L57 117L1 117L5 111L4 7Z']
}
function brand(key){
 let seed=921;const rand=()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296)
 let x=8,paths=''
 for(let c of 'HUNTING GAME'){
 if(c===' '){x+=35;continue}
 const [w,p]=letters[c]
 paths+='<path transform="translate('+x+',10)" fill-rule="evenodd" d="'+p+'"/>'
 x+=w+6
 }
 let upper='',off=0
 for(let c of 'UNTITLED'){
  let [w,p]=letters[c];upper+='<path transform="translate('+off+',0)" fill-rule="evenodd" d="'+p+'"/>';off+=w+32
 }
 const span=(off-32)*.43, gap=(x-span)/2
 paths='<g transform="translate('+gap+',10) scale(.43)">'+upper+'</g><path d="M12 35L'+(gap-22)+' 31v8ZM'+(x-12)+' 35L'+(x-gap+22)+' 31v8Z"/><g transform="translate(0,62)">'+paths+'</g>'
 let scratches=''
 for(let i=0;i<1900;i++){
 const a=rand()*x,b=rand()*200,l=rand()**5*4+.12
 scratches+='M'+a.toFixed(1)+' '+b.toFixed(1)+'l'+(l*.33).toFixed(2)+' '+(-l).toFixed(1)+' .4 .45z '
 }
 for(let i=0;i<45;i++)scratches+='M'+(x*rand()).toFixed(1)+' '+(rand()*155).toFixed(1)+'l2 -22 0.3 20z '
 return Buffer.from('<svg xmlns="http://www.w3.org/2000/svg" width="'+x*7+'" height="1428" viewBox="0 0 '+x+' 204"><defs><mask id="cut"><rect width="100%" height="100%" fill="white"/><path fill="black" d="'+scratches+'"/></mask></defs><g fill="#071112" stroke="#071112" stroke-width="4" stroke-linejoin="round" transform="translate(0 1.5)">'+paths+'</g><g mask="url(#cut)" fill="'+(key==='A'?'#f9edd1':'#ffd995')+'">'+paths+'</g></svg>')
}

module.exports=brand
if(require.main===module){
 const fs=require('node:fs'), sharp=require('sharp')
 const path='Assets/Resources/Textures/Print.png'
 ;(async()=>{
  const word=await sharp(brand('A')).resize(600,150,{fit:'contain',background:'#0000'}).png().toBuffer()
  const atlas=await sharp(fs.readFileSync(path)).composite([
   {input:{create:{width:600,height:364,channels:4,background:'#fff'}},left:0,top:320,blend:'dest-out'},
   {input:word,left:0,top:320}
  ]).png().toBuffer()
  fs.writeFileSync(path,atlas)
 })()
}
