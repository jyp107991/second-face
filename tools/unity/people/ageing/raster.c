// A small rasteriser for the heads: triangles with a texture, tangent-space normals from the texture's own directions, three lights (key with a
// shadow map), a soft wrapped diffuse for skin and a broad highlight. Colours linear in, linear out (RGBA, 4 samples a pixel).
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <float.h>
typedef struct { const float *p; int w,h,c; } Tex;
static void samp(const Tex*t,float u,float v,float*o){ u-=floorf(u); v-=floorf(v); float x=u*t->w-.5f,y=(1-v)*t->h-.5f; int x0=(int)floorf(x),y0=(int)floorf(y); float fx=x-x0,fy=y-y0;
  for(int k=0;k<t->c;k++){ float s=0; for(int j=0;j<2;j++)for(int i=0;i<2;i++){ int a=(x0+i+t->w)%t->w,b=y0+j; if(b<0)b=0; if(b>=t->h)b=t->h-1; s+=t->p[(b*t->w+a)*t->c+k]*(i?fx:1-fx)*(j?fy:1-fy);} o[k]=s; } }
static void norm(float*a){ float l=sqrtf(a[0]*a[0]+a[1]*a[1]+a[2]*a[2]); if(l<1e-9f)l=1e-9f; a[0]/=l;a[1]/=l;a[2]/=l; }
static float dot(const float*a,const float*b){ return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]; }
static void cross(const float*a,const float*b,float*o){ o[0]=a[1]*b[2]-a[2]*b[1]; o[1]=a[2]*b[0]-a[0]*b[2]; o[2]=a[0]*b[1]-a[1]*b[0]; }
// pos: n*3*3, nrm: n*3*3, uv: n*3*2, mat: n (0 head, 1 cards); cam: right,up,back (rows), origin, focal (px); out: W*H*4
void render(int n,const float*pos,const float*nrm,const float*uv,const int*mat,const float*cam,int W,int H,
            const float*col,int cw,int ch,const float*nm,int nw,int nh,const float*card,int aw,int ah,const float*lights,float*out,float*shadow,int S,const float*lcam,float lscale){
  Tex T={col,cw,ch,3},N={nm,nw,nh,3},C={card,aw,ah,4}; const float*R=cam,*U=cam+3,*B=cam+6,*O=cam+9; float f=cam[12];
  const float*LR=lcam,*LU=lcam+3,*LB=lcam+6; for(int i=0;i<S*S;i++)shadow[i]=-FLT_MAX;
  for(int t=0;t<n;t++){ float q[3][3]; for(int k=0;k<3;k++){ const float*p=pos+t*9+k*3; q[k][0]=dot(p,LR)*lscale+S*.5f; q[k][1]=S*.5f-dot(p,LU)*lscale; q[k][2]=dot(p,LB);} 
    float A=(q[1][0]-q[0][0])*(q[2][1]-q[0][1])-(q[2][0]-q[0][0])*(q[1][1]-q[0][1]); if(fabsf(A)<1e-6f)continue;
    int x0=(int)fminf(q[0][0],fminf(q[1][0],q[2][0])),x1=(int)fmaxf(q[0][0],fmaxf(q[1][0],q[2][0]))+1,y0=(int)fminf(q[0][1],fminf(q[1][1],q[2][1])),y1=(int)fmaxf(q[0][1],fmaxf(q[1][1],q[2][1]))+1;
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>=S)x1=S-1; if(y1>=S)y1=S-1;
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){ float px=x+.5f,py=y+.5f; float b1=((px-q[0][0])*(q[2][1]-q[0][1])-(q[2][0]-q[0][0])*(py-q[0][1]))/A,b2=((q[1][0]-q[0][0])*(py-q[0][1])-(px-q[0][0])*(q[1][1]-q[0][1]))/A,b0=1-b1-b2; if(b0<0||b1<0||b2<0)continue;
      if(mat[t]){ float a[4],u=b0*uv[t*6]+b1*uv[t*6+2]+b2*uv[t*6+4],v=b0*uv[t*6+1]+b1*uv[t*6+3]+b2*uv[t*6+5]; samp(&C,u,v,a); if(a[3]<.35f)continue; }
      float d=b0*q[0][2]+b1*q[1][2]+b2*q[2][2]; if(d>shadow[y*S+x])shadow[y*S+x]=d; } }
  float*z=malloc(sizeof(float)*W*H); for(int i=0;i<W*H;i++)z[i]=FLT_MAX;
  for(int t=0;t<n;t++){ float q[3][3]; int bad=0; for(int k=0;k<3;k++){ float d[3]; for(int j=0;j<3;j++)d[j]=pos[t*9+k*3+j]-O[j]; float zc=-dot(d,B); if(zc<.05f)bad=1; q[k][2]=1/zc; q[k][0]=W*.5f+f*dot(d,R)/zc; q[k][1]=H*.5f-f*dot(d,U)/zc; } if(bad)continue;
    float A=(q[1][0]-q[0][0])*(q[2][1]-q[0][1])-(q[2][0]-q[0][0])*(q[1][1]-q[0][1]); if(fabsf(A)<1e-6f)continue; if(!mat[t]&&A>0)continue;
    int x0=(int)fminf(q[0][0],fminf(q[1][0],q[2][0])),x1=(int)fmaxf(q[0][0],fmaxf(q[1][0],q[2][0]))+1,y0=(int)fminf(q[0][1],fminf(q[1][1],q[2][1])),y1=(int)fmaxf(q[0][1],fmaxf(q[1][1],q[2][1]))+1;
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>=W)x1=W-1; if(y1>=H)y1=H-1; if(x0>x1||y0>y1)continue;
    float e1[3],e2[3],T0[3]; for(int j=0;j<3;j++){ e1[j]=pos[t*9+3+j]-pos[t*9+j]; e2[j]=pos[t*9+6+j]-pos[t*9+j]; } const float*w=uv+t*6; float du1=w[2]-w[0],dv1=w[3]-w[1],du2=w[4]-w[0],dv2=w[5]-w[1],det=du1*dv2-du2*dv1,sg=det<0?-1:1;
    for(int j=0;j<3;j++)T0[j]=sg*(e1[j]*dv2-e2[j]*dv1);
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){ float px=x+.5f,py=y+.5f; float b1=((px-q[0][0])*(q[2][1]-q[0][1])-(q[2][0]-q[0][0])*(py-q[0][1]))/A,b2=((q[1][0]-q[0][0])*(py-q[0][1])-(px-q[0][0])*(q[1][1]-q[0][1]))/A,b0=1-b1-b2; if(b0<0||b1<0||b2<0)continue;
      float iz=b0*q[0][2]+b1*q[1][2]+b2*q[2][2],zc=1/iz; if(zc>=z[y*W+x])continue; float c0=b0*q[0][2]*zc,c1=b1*q[1][2]*zc,c2=b2*q[2][2]*zc;
      float u=c0*w[0]+c1*w[2]+c2*w[4],v=c0*w[1]+c1*w[3]+c2*w[5],a[4]; if(mat[t]){ samp(&C,u,v,a); if(a[3]<.35f)continue; } else samp(&T,u,v,a);
      z[y*W+x]=zc; float nn[3],p[3]; for(int j=0;j<3;j++){ nn[j]=c0*nrm[t*9+j]+c1*nrm[t*9+3+j]+c2*nrm[t*9+6+j]; p[j]=c0*pos[t*9+j]+c1*pos[t*9+3+j]+c2*pos[t*9+6+j]; } norm(nn);
      float V[3]={O[0]-p[0],O[1]-p[1],O[2]-p[2]}; norm(V); if(mat[t]&&dot(nn,V)<0)for(int j=0;j<3;j++)nn[j]=-nn[j];
      if(!mat[t]){ float m[3],tt[3],bb[3]; samp(&N,u,v,m); for(int j=0;j<3;j++)m[j]=m[j]*2-1; float d=dot(T0,nn); for(int j=0;j<3;j++)tt[j]=T0[j]-nn[j]*d; norm(tt); cross(nn,tt,bb); for(int j=0;j<3;j++)bb[j]*=sg; float g[3]; for(int j=0;j<3;j++)g[j]=tt[j]*m[0]+bb[j]*m[1]+nn[j]*m[2]; norm(g); memcpy(nn,g,sizeof g); }
      float l=a[0]*.2126f+a[1]*.7152f+a[2]*.0722f,sum[3]; float up=.5f+.5f*nn[2]; for(int j=0;j<3;j++)sum[j]=a[j]*(.10f+.13f*up); float sp=0;
      for(int i=0;i<3;i++){ const float*g=lights+i*4; float d=dot(nn,g),vis=1; if(i==0){ float lx=dot(p,LR)*lscale+S*.5f,ly=S*.5f-dot(p,LU)*lscale,lz=dot(p,LB); vis=0; for(int b=-2;b<=2;b++)for(int e=-2;e<=2;e++){ int sx=(int)(lx+e*1.5f),sy=(int)(ly+b*1.5f); vis+=(sx<0||sy<0||sx>=S||sy>=S||shadow[sy*S+sx]<lz+.0035f)?1:0; } vis/=25; }
        static const float wrap[3]={.26f,.12f,.07f}; for(int j=0;j<3;j++){ float wd=(d+wrap[j])/(1+wrap[j]); if(wd<0)wd=0; float ds=d>0?d:0; sum[j]+=a[j]*g[3]*(vis*wd+(1-vis)*0*ds); }
        float hv[3]={g[0]+V[0],g[1]+V[1],g[2]+V[2]}; norm(hv); float nh_=dot(nn,hv); if(nh_>0&&d>0){ float r=.5f,a2=r*r*r*r,dn=nh_*nh_*(a2-1)+1; sp+=g[3]*vis*d*.028f*a2/(dn*dn)*.45f; } }
      if(mat[t]||l<.03f)sp*=.4f; for(int j=0;j<3;j++)out[(y*W+x)*4+j]=sum[j]+sp; out[(y*W+x)*4+3]=1; } }
  free(z); }
