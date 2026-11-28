'use strict';
const fs = require('node:fs');
const tau = 2 * Math.PI;
const rad = degrees => degrees * Math.PI / 180;
const add = (a,b) => a.map((v,i) => v+b[i]);
const sub = (a,b) => a.map((v,i) => v-b[i]);
const scale = (a,s) => a.map(v => v*s);
const mix = (a,b,t) => a.map((v,i) => v+(b[i]-v)*t);
const dot = (a,b) => a.reduce((total,v,i) => total+v*b[i],0);
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const unit = a => scale(a, 1/(Math.hypot(...a)||1));
const rgb = hex => hex.match(/../g).map(component => parseInt(component,16)/255);
const polar = (radius, angle, z) => [radius*Math.cos(angle),radius*Math.sin(angle),z];
const srgbLinear = n => n <= .04045 ? n/12.92 : Math.pow((n+.055)/1.055,2.4);
const finishes = [
  {name:'Satin yellow gold', color:rgb('efb542'), metal:.71, rough:.28},
  {name:'Polished pale gold', color:rgb('ffe294'), metal:.77, rough:.19},
  {name:'Dark bronze', color:rgb('60441d'), metal:.65, rough:.42},
  {name:'Machined gold edge', color:rgb('bc741c'), metal:.78, rough:.32},
  {name:'Faceted amber', color:rgb('f3af23'), metal:.38, rough:.28},
  {name:'Ivory enamel', color:rgb('fffbef'), metal:.08, rough:.3},
  {name:'Enamel bevel', color:rgb('f4d99a'), metal:.33, rough:.32}
];
const triangles = [];

function put(material, points, normals, colors) {
  const face = cross(sub(points[1],points[0]),sub(points[2],points[0]));
  if (Math.hypot(...face) < 1e-8) return;
  const order = dot(face,normals.reduce(add)) < 0 ? [0,2,1] : [0,1,2];
  const tint = colors || [finishes[material].color, finishes[material].color, finishes[material].color];
  triangles.push({material, corners:order.map(i => ({p:points[i], n:normals[i], c:tint[i]}))});
}

function quad(material, p, n) {
  put(material,[p[0],p[1],p[2]],[n[0],n[1],n[2]]);
  put(material,[p[0],p[2],p[3]],[n[0],n[2],n[3]]);
}

function band(inner, outer, height, bevel, from, to, faceMaterial, bevelMaterial, edgeMaterial) {
  const shoulder = height - bevel;
  const profile = [
    [inner,-shoulder],[inner,shoulder],[inner+bevel,height],[outer-bevel,height],
    [outer,shoulder],[outer,-shoulder],[outer-bevel,-height],[inner+bevel,-height]
  ];
  const material = [edgeMaterial,bevelMaterial,faceMaterial,bevelMaterial,edgeMaterial,bevelMaterial,faceMaterial,bevelMaterial];
  const sections = Math.max(4,Math.ceil((to-from)*.24));
  for (let step=0;step<sections;step++) {
    const a=rad(from+(to-from)*step/sections), b=rad(from+(to-from)*(step+1)/sections);
    for (let i=0;i<profile.length;i++) {
      const [r,z]=profile[i], [rNext,zNext]=profile[(i+1)%profile.length];
      const na=unit(polar(z-zNext,a,rNext-r)), nb=unit(polar(z-zNext,b,rNext-r));
      quad(material[i],[polar(r,a,z),polar(r,b,z),polar(rNext,b,zNext),polar(rNext,a,zNext)],[na,nb,nb,na]);
    }
  }
  if (to-from >= 360) return;
  for (const [cut,direction] of [[from,-1],[to,1]]) {
    const angle=rad(cut), normal=polar(direction,angle+Math.PI/2,0);
    const center=polar((inner+outer)/2,angle,0);
    for (let i=0;i<profile.length;i++) {
      const [r,z]=profile[i], [rNext,zNext]=profile[(i+1)%profile.length];
      put(edgeMaterial,[center,polar(r,angle,z),polar(rNext,angle,zNext)],[normal,normal,normal]);
    }
  }
}

// The arc breaks, recessed bronze plate, broad bevels, and stepped bezel are physical parts.
band(.485,.780,.067,.013,0,360,2,3,2);
band(.725,.775,.074,.012,0,360,2,0,3);
band(.742,.923,.084,.026,-104,114,0,1,3);
band(.746,.915,.080,.025,151,214,0,1,3);
band(.780,.896,.069,.017,228,240,0,1,3);
band(.516,.579,.129,.023,0,360,0,1,3);
band(.536,.557,.142,.008,0,360,1,1,3);

function ray(degrees, length, width, peak) {
  const a=rad(degrees);
  const point = (u,v,z) => [u*Math.cos(a)-v*Math.sin(a),u*Math.sin(a)+v*Math.cos(a),z];
  const rim = [[.470,-width*.63],[.635,-width],[length,0],[.635,width],[.470,width*.63]];
  for (const side of [-1,1]) {
    const ridge = point(.615,0,peak*side);
    for (let i=0;i<rim.length;i++) {
      const [r,w]=rim[i], [nextR,nextW]=rim[(i+1)%rim.length];
      const tipHeight = length > 1 ? .099 : .075;
      const z = r===length ? tipHeight : .077;
      const nextZ = nextR===length ? tipHeight : .077;
      const low=point(r,w,z*side), high=point(nextR,nextW,nextZ*side);
      let n=unit(cross(sub(low,ridge),sub(high,ridge)));
      if (n[2]*side<0) n=scale(n,-1);
      put(i<=1 ? 1 : 0,[ridge,low,high],[n,n,n]);
      if (side>0) {
        const nEdge=unit(point(nextW-w,r-nextR,0));
        quad(3,[low,high,point(nextR,nextW,-nextZ),point(r,w,-z)],[nEdge,nEdge,nEdge,nEdge]);
      }
    }
  }
}

for (let i=0;i<8;i++) {
  if (i%2===0) ray(i*45,i===2||i===6 ? 1.035 : 1.015,.103,.168);
  else ray(i*45,.807,.054,.146);
}

function dome(side) {
  const rings=[.134,.265,.383,.477,.526,.545];
  const heights=[.226,.217,.199,.174,.145,.118];
  const spokes=16;
  function point(ring, spoke) {
    if (ring<0) return [0,0,.231*side];
    spoke = (spoke + spokes) % spokes;
    const angle=tau*(spoke+(ring%2)*.50)/spokes;
    const variation=ring<=3 ? 1+.061*Math.sin(spoke*2.94+ring*1.63) : 1;
    const rise=ring<=3 ? .006*Math.sin(spoke*5.91+ring*2.71) : 0;
    return polar(rings[ring]*variation,angle,(heights[ring]+rise)*side);
  }
  function face(tri, index) {
    let n=unit(cross(sub(tri[1],tri[0]),sub(tri[2],tri[0])));
    if (n[2]*side<0) n=scale(n,-1);
    const tone = .91+.10*Math.sin(index*2.399)+.033*Math.sin(index*6.98);
    const colors=tri.map(p => {
      const warmth = Math.max(0,Math.min(1,(p[1]+.49)/1.0));
      return scale(mix(rgb('f0971e'),rgb('ffcf3d'),warmth),tone).map(value=>Math.min(1,value));
    });
    const normals=tri.map(p=>unit(mix(n,unit([p[0]*.78,p[1]*.78,side]),.28)));
    put(4,tri,normals,colors);
  }
  let index=0;
  for (let i=0;i<spokes;i++) {
    face([point(-1,0),point(0,i),point(0,i+1)],index++);
  }
  for (let ring=0;ring<rings.length-1;ring++) {
    for (let i=0;i<spokes;i++) {
      const a=point(ring,i), b=point(ring,i+1);
      const c=point(ring+1,i), d=point(ring+1,i+1);
      if (ring%2===0) {
        face([a,c,b],index++);
        face([b,c,d],index++);
      } else {
        face([a,c,d],index++);
        face([a,d,b],index++);
      }
    }
  }
}

function enamel(side) {
  const outline=[[-.109,-.313],[-.014,-.300],[-.014,-.046],[.096,-.046],
    [.106,.041],[-.014,.041],[-.014,.207],[.133,.207],[.143,.306],[-.109,.304]];
  const trianglesF=[[0,1,2],[0,2,5],[0,5,6],[0,6,9],[2,3,4],[2,4,5],[6,7,8],[6,8,9]];
  const xy=(p,z)=>[p[0]*side-.013*side,p[1]+.003,z*side];
  const start=outline.map(p=>xy(p,.210)), top=outline.map(p=>xy(p,.264));
  const flat=[0,0,side];
  for (const indices of trianglesF) {
    put(5,indices.map(i=>top[i]),[flat,flat,flat]);
  }
  for (let i=0;i<top.length;i++) {
    const next=(i+1)%top.length;
    const delta=sub(top[next],top[i]);
    const n=unit([delta[1]*side,-delta[0]*side,0]);
    quad(6,[top[i],top[next],start[next],start[i]],[n,n,n,n]);
  }
}

dome(1);
dome(-1);
enamel(1);
enamel(-1);

function nativeModel(filename) {
  const bytes=Buffer.allocUnsafe(4+triangles.length*109);
  let offset=bytes.writeUInt32LE(triangles.length);
  for (const {material,corners} of triangles) {
    offset=bytes.writeUInt8(material,offset);
    for (const {p,n,c} of corners) {
      for (const number of [...p,...n,...c]) offset=bytes.writeFloatLE(number,offset);
    }
  }
  fs.writeFileSync(filename,bytes);
}

function glb(filename) {
  const views=[], accessors=[], chunks=[];
  let cursor=0;
  function attribute(corners,key,transform) {
    const data=Buffer.allocUnsafe(corners.length*12);
    const min=[Infinity,Infinity,Infinity], max=[-Infinity,-Infinity,-Infinity];
    corners.forEach((corner,i)=>{
      transform(corner[key]).forEach((raw,j)=>{
        const value=Math.fround(raw);
        min[j]=Math.min(min[j],value);
        max[j]=Math.max(max[j],value);
        data.writeFloatLE(value,12*i+4*j);
      });
    });
    const view=views.length;
    views.push({buffer:0,byteOffset:cursor,byteLength:data.length,target:34962});
    chunks.push(data);
    cursor+=data.length;
    const accessor=accessors.length;
    const meta={bufferView:view,componentType:5126,count:corners.length,type:'VEC3'};
    if (key==='p') Object.assign(meta,{min,max});
    accessors.push(meta);
    return accessor;
  }
  const primitives=finishes.map((_,material)=>{
    const corners=triangles.filter(t=>t.material===material).flatMap(t=>t.corners);
    return {material,attributes:{
      POSITION:attribute(corners,'p',v=>v),
      NORMAL:attribute(corners,'n',v=>v),
      COLOR_0:attribute(corners,'c',v=>v.map(srgbLinear)),
    }};
  });
  const document={
    asset:{version:'2.0',generator:'Token Mesh Builder'},
    scene:0,scenes:[{name:'Gold Compass Token',nodes:[0]}],
    nodes:[{name:'Gold Compass Token',mesh:0}],
    meshes:[{name:'Beveled token with faceted amber and enamel',primitives}],
    materials:finishes.map(finish=>({
      name:finish.name,pbrMetallicRoughness:{
        baseColorFactor:[1,1,1,1],metallicFactor:finish.metal,roughnessFactor:finish.rough
      }
    })),
    buffers:[{byteLength:cursor}],bufferViews:views,accessors
  };
  const json=Buffer.from(JSON.stringify(document));
  const length=(json.length+3)&~3;
  const body=Buffer.alloc(length,32);
  json.copy(body);
  const header=Buffer.alloc(20);
  header.write('glTF',0);
  header.writeUInt32LE(2,4);
  header.writeUInt32LE(28+length+cursor,8);
  header.writeUInt32LE(length,12);
  header.write('JSON',16);
  const bin=Buffer.alloc(8);
  bin.writeUInt32LE(cursor,0);
  bin.write('BIN\0',4);
  fs.writeFileSync(filename,Buffer.concat([header,body,bin,...chunks]));
}
nativeModel(process.argv[2]);
glb(process.argv[3]);
console.log(triangles.length+' triangles across '+finishes.length+' materials.');

