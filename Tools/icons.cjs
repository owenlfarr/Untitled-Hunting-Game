// Art for the field guide, generated directly on a low-resolution grid.
const {createCanvas}=require('@napi-rs/canvas');
module.exports=function icons(g){
const W='#cb8548',L='#ffd887',H='#884931',C='#592f24',S='#abbcc1',T='#f1e7bb',D='#44525b',K='#19232b',A='#b2c769',G='#668a56',B='#60b9cd',R='#c44136',F='#ff9241';
for(let i=1;i<56;i++){
 let canvas=createCanvas(24,24),p=canvas.getContext('2d');
 const b=(x,y,w,h,c)=>{p.fillStyle=c;p.fillRect(x|0,y|0,w|0,h|0)};
 const l=(x,y,u,v,d,c)=>{let n=Math.max(Math.abs(x-u),Math.abs(y-v),1);for(let j=0;j<=n;j++)b(Math.round(x+(u-x)*j/n)-Math.floor(d/2),Math.round(y+(v-y)*j/n)-Math.floor(d/2),d,d,c)};
 const o=(x,y,r,c)=>{for(let j=-r;j<=r;j++){let h=Math.round(Math.sqrt(r*r-j*j));b(x-h,y+j,2*h+1,1,c)}};
 const shaft=(width=2)=>{l(4,20,18,5,width+1,H);l(4,19,18,4,width,W);l(5,18,17,6,1,L)};
 const fire=()=>{for(let x=0;x<9;x++){let y=[6,4,5,2,1,5,7,4,6][x];b(8+x,y,1,12-y,R);b(8+x,y+2,1,11-y,F)}b(11,6,2,6,L);b(10,9,4,4,T)};
 const cross=()=>{b(10,9,4,9,R);b(7,12,10,3,R)};
 const medical=()=>{b(3,7,18,13,T);b(3,18,18,2,S);b(8,4,8,3,H);cross()};
 switch(i){
 case 1:case 30:shaft();l(9,4,18,12,5,D);l(10,3,19,11,3,S);if(i==1){l(13,12,17,15,5,D);l(12,12,16,16,2,T)}else{l(8,5,11,2,3,T);l(17,14,21,10,3,T)}break;
 case 2:l(3,5,19,20,1,T);l(3,4,11,5,2,L);l(11,5,18,12,2,W);l(18,12,19,20,2,L);l(12,6,16,10,3,H);break;
 case 3:case 31:l(4,20,10,14,4,H);l(6,13,11,18,2,L);l(10,14,19,5,i===3?3:5,S);l(9,13,20,2,1,T);l(11,15,20,5,1,D);break;
 case 4:case 5:l(4,19,10,13,5,H);l(3,20,9,14,2,W);l(8,15,16,7,3,D);l(13,10,21,2,2,S);l(12,13,17,8,2,W);if(i==4){l(7,11,14,4,3,K);l(7,10,14,3,1,B);b(13,4,3,2,S)}else l(14,12,21,5,2,D);break;
 case 6:for(let x of [7,16]){b(x-3,4,6,6,S);b(x-4,8,8,9,D);o(x,16,4,S);o(x,16,3,B);b(x-1,14,1,2,T)}b(10,9,4,5,K);break;
 case 7:b(10,10,4,12,W);b(9,11,6,4,H);fire();break;
 case 8:case 29:shaft(1);b(17,3,4,5,S);b(14,5,5,4,D);l(15,6,20,3,2,T);if(i==8){b(3,15,3,6,R);b(4,19,6,3,F)}else l(3,18,7,14,2,C);break;
 case 9:case 10:for(let a=0;a<2;a++){let x=5+a*8;b(x+1,4+a*2,4,6,H);b(x,8+a*2,6,11,i==9?W:R);b(x,8+a*2,2,10,i==9?L:F);b(x-1,18,8,3,L)}break;
 case 11:for(let j=0;j<3;j++){let x=5+j*6,y=13+(j%2)*4;l(x,y,x+4,y-8,6,H);l(x-1,y-1,x+3,y-9,2,W);o(x,y,3,L);o(x,y,1,W)}break;
 case 12:o(9,13,6,D);o(14,12,6,S);b(6,9,8,5,S);b(11,7,5,2,T);b(13,15,7,4,D);break;
 case 13:shaft(1);l(10,12,10,6,2,W);l(15,8,20,9,2,H);break;
 case 14:for(let j=0;j<5;j++)l(10,20,3+j*4,7-j%3*2,2,j%2?G:A);b(7,14,7,2,H);break;
 case 15:for(let j of [0,1,2]){o([7,15,11][j],[12,11,17][j],4,'#713149');o([6,14,10][j],[11,10,16][j],3,'#bd4571');b([5,13,9][j],[9,8,14][j],2,2,T)}l(11,8,6,4,3,A);l(11,7,17,3,3,G);break;
 case 16:b(6,5,12,15,H);l(5,3,17,19,5,W);l(4,19,18,4,4,W);b(8,6,7,11,L);break;
 case 17:l(4,17,15,6,6,D);l(3,16,14,5,2,S);b(11,11,9,7,H);b(13,12,3,2,L);b(17,15,2,2,K);break;
 case 18:case 23:b(4,7,16,12,S);b(4,6,16,10,T);l(5,17,19,17,1,D);if(i==23)cross();else{b(8,6,2,9,'#cbaf92');b(12,6,1,9,'#cbaf92')}break;
 case 19:case 20:case 32:l(5,17,15,8,10,i==19?R:C);l(5,16,15,7,7,i==19?'#f2837a':W);o(15,7,3,T);o(15,7,1,H);for(let n=0;n<3;n++)l(5+n*3,15-n*2,8+n*3,18-n*2,1,i==19?T:H);break;
 case 21:case 22:case 28:case 33:b(9,3,6,6,D);b(8,3,8,2,S);b(6,8,12,13,S);b(7,10,10,10,i==21?B:i==22?H:i==33?'#ae4878':G);b(8,10,2,6,T);break;
 case 24:case 34:for(let j of [-1,1]){l(12+4*j,6,12+8*j,14,4,i==24?W:D);b(10+3*j,5,5,16,i==24?H:S)}b(11,6,2,15,L);b(7,4,10,3,T);if(i==34)for(let j=0;j<3;j++)b(7,9+j*4,10,2,D);break;
 case 25:b(7,5,10,16,D);b(10,3,4,3,S);b(7,5,10,6,F);b(11,6,2,4,T);b(10,7,4,2,T);b(8,12,2,7,S);break;
 case 26:l(5,19,14,10,5,D);l(4,18,13,9,1,S);l(12,7,17,12,5,S);l(15,5,20,10,4,L);l(16,4,21,9,1,T);break;
 case 27:case 53:for(let j=0;j<6;j++)b(3+j*3,6+Math.abs(3-j),2,7,S);b(3,14,18,3,D);b(6,18,12,2,H);b(10,11,4,4,L);break;
 case 35:medical();break;
 case 40:fire();l(4,19,19,13,4,H);l(4,14,19,19,4,W);for(let j=0;j<5;j++)o(4+j*4,20-j%2,2,S);break;
 case 41:case 46:case 54:for(let j=0;j<5;j++){let y=6+j*3;l(7-j,y,21-j,y+(i==46?-5:1),3,C);l(7-j,y-1,21-j,y+(i==46?-6:0),2,i==54?S:W)}break;
 case 42:case 43:case 44:case 47:case 55:for(let j=0;j<6;j++){if(i!=47||j%3===0)b(3,5+j*3,18,2,j%2?W:H)}b(3,3,2,18,L);b(19,3,2,18,W);if(i==43)b(8,8,8,6,K);if(i==44||i==55){b(7,7,10,15,K);if(i==44){b(8,8,8,13,H);b(13,14,2,2,L)}}break;
 case 45:l(3,14,11,5,4,H);l(11,5,20,14,4,W);b(6,15,12,3,H);l(3,13,11,4,1,L);break;
 case 48:b(3,7,18,14,H);b(3,6,18,5,W);b(3,6,18,1,L);b(5,7,2,14,D);b(17,7,2,14,D);b(10,10,4,5,L);break;
 case 49:b(5,11,3,10,H);b(16,11,3,10,W);b(2,9,20,4,W);b(2,9,20,1,L);b(5,5,5,4,S);l(13,7,19,4,2,W);b(17,3,3,4,S);break;
 case 50:b(5,6,14,15,W);b(6,6,3,15,L);b(5,9,14,2,D);b(5,17,14,2,D);b(5,4,14,3,B);break;
 case 51:for(let j=0;j<5;j++){b(3+j*4,6+j%2,3,14,H);b(4+j*4,4+j%2,1,5,L)}b(2,13,20,3,W);break;
 case 52:b(5,6,3,16,W);b(16,6,3,16,H);l(5,21,17,11,1,W);l(6,11,17,21,1,L);b(3,9,18,3,H);b(2,4,20,2,L);break;
 }
 let x=616+(i%8)*48,y=80+Math.floor(i/8)*48;
 g.imageSmoothingEnabled=false;g.drawImage(canvas,x,y,48,48);
}
};
