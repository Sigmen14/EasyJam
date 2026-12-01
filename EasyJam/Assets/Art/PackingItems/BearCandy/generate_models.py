from __future__ import annotations
import os, math, json
from dataclasses import dataclass
import numpy as np
import trimesh
from PIL import Image, ImageFilter
import vtk
from vtk.util import numpy_support

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('BEAR_CANDY_OUT', SCRIPT_DIR if os.path.basename(SCRIPT_DIR) == 'BearCandy' else os.path.join(SCRIPT_DIR, 'BearCandy'))
os.makedirs(OUT, exist_ok=True)

@dataclass
class Part:
    name: str
    mesh: trimesh.Trimesh
    material: str

MATERIALS = {
    'fur_dark':   ((0.39,0.19,0.105),(0.08,0.035,0.018),0.12,18),
    'fur':        ((0.67,0.36,0.18),(0.12,0.055,0.025),0.10,22),
    'fur_light':  ((0.82,0.53,0.31),(0.16,0.085,0.045),0.12,22),
    'cream':      ((0.96,0.82,0.64),(0.25,0.18,0.12),0.16,28),
    'ear_inner':  ((0.48,0.23,0.16),(0.12,0.04,0.025),0.12,20),
    'nose':       ((0.105,0.060,0.052),(0.22,0.15,0.12),0.58,72),
    'eye':        ((0.045,0.025,0.022),(0.30,0.23,0.18),0.62,90),
    'white':      ((1.00,0.94,0.82),(0.22,0.18,0.12),0.30,55),
    'scarf_red':  ((0.60,0.075,0.095),(0.12,0.025,0.025),0.22,35),
    'scarf_light':((0.83,0.17,0.17),(0.20,0.04,0.04),0.24,38),
    'gold':       ((0.94,0.63,0.20),(0.23,0.13,0.035),0.72,90),
    'candy_white':((0.98,0.95,0.86),(0.18,0.17,0.13),0.70,100),
    'candy_red':  ((0.70,0.035,0.055),(0.18,0.02,0.02),0.78,110),
    'shine':      ((1.0,0.98,0.90),(0.30,0.24,0.17),0.82,120),
}

parts_bear: list[Part] = []
parts_candy: list[Part] = []

def sphere(name, center, scale, mat, parts, subdivisions=2, rotation=None):
    counts = {1:[5,4], 2:[6,5], 3:[16,12]}[subdivisions]
    m = trimesh.creation.uv_sphere(radius=1.0, count=counts)
    if rotation is not None:
        m.apply_transform(trimesh.transformations.rotation_matrix(rotation[0], rotation[1]))
    m.apply_scale(scale)
    m.apply_translation(center)
    m.remove_unreferenced_vertices()
    parts.append(Part(name, m, mat))
    return m

def tube_mesh(points, radius, sections=16, name='tube', mat='fur_dark', parts=None, radius_y=None):
    pts=np.asarray(points,dtype=float)
    # Resample polyline to evenly spaced samples for a smooth, uniform tube.
    seg=np.linalg.norm(np.diff(pts,axis=0),axis=1)
    cumulative=np.concatenate([[0],np.cumsum(seg)])
    total=cumulative[-1]
    sample=np.linspace(0,total,max(12,min(64,int(total/max(radius*3.5,0.035)))))
    pp=np.column_stack([np.interp(sample,cumulative,pts[:,k]) for k in range(3)])
    verts=[]; faces=[]
    ry=radius if radius_y is None else radius_y
    for i,p in enumerate(pp):
        tangent=pp[min(i+1,len(pp)-1)]-pp[max(i-1,0)]
        tangent=tangent/(np.linalg.norm(tangent)+1e-9)
        # Stable frame for curves lying mostly in XY.
        n=np.array([-tangent[1],tangent[0],0.0])
        if np.linalg.norm(n)<1e-6: n=np.array([1.,0.,0.])
        n=n/(np.linalg.norm(n)+1e-9)
        b=np.cross(tangent,n); b=b/(np.linalg.norm(b)+1e-9)
        for j in range(sections):
            a=2*math.pi*j/sections
            v=p+radius*math.cos(a)*n+ry*math.sin(a)*b
            verts.append(v)
    for i in range(len(pp)-1):
        for j in range(sections):
            a=i*sections+j; b=i*sections+(j+1)%sections
            c=(i+1)*sections+(j+1)%sections; d=(i+1)*sections+j
            faces.extend([[a,b,c],[a,c,d]])
    mesh=trimesh.Trimesh(vertices=np.asarray(verts),faces=np.asarray(faces),process=False)
    mesh.fix_normals()
    if parts is not None: parts.append(Part(name,mesh,mat))
    return mesh

def add_bear():
    p=parts_bear
    # Plump, overlapping plush silhouette.
    sphere('Body_round_plush', (0,-0.38,0.00), (0.67,0.78,0.47), 'fur', p,3)
    sphere('Head_round_plush', (0,0.70,0.05), (0.66,0.64,0.50), 'fur_light', p,3)
    # Ears with recessed velvet centers.
    sphere('Ear_left', (-0.49,1.19,0.03), (0.27,0.30,0.24), 'fur', p,2,(-0.22,(0,0,1)))
    sphere('Ear_right', (0.49,1.19,0.03), (0.27,0.30,0.24), 'fur', p,2,(0.22,(0,0,1)))
    sphere('Ear_inner_left', (-0.49,1.20,0.235), (0.155,0.185,0.055), 'ear_inner', p,2)
    sphere('Ear_inner_right', (0.49,1.20,0.235), (0.155,0.185,0.055), 'ear_inner', p,2)
    # Soft arms and feet, slightly tucked inward.
    sphere('Arm_left',(-0.70,-0.28,0.02),(0.31,0.48,0.31),'fur',p,2,(-0.34,(0,0,1)))
    sphere('Arm_right',(0.70,-0.28,0.02),(0.31,0.48,0.31),'fur',p,2,(0.34,(0,0,1)))
    sphere('Leg_left',(-0.39,-0.95,0.06),(0.37,0.34,0.37),'fur',p,2)
    sphere('Leg_right',(0.39,-0.95,0.06),(0.37,0.34,0.37),'fur',p,2)
    # Paw pads and tiny toe beans.
    sphere('Paw_pad_left',(-0.39,-1.04,0.395),(0.205,0.17,0.07),'cream',p,2)
    sphere('Paw_pad_right',(0.39,-1.04,0.395),(0.205,0.17,0.07),'cream',p,2)
    for side in [-1,1]:
        for dx,dy in [(-0.12,0.16),(0,0.205),(0.12,0.16)]:
            sphere('Paw_toe', (side*0.39+dx,-1.04+dy,0.443),(0.045,0.052,0.027),'fur_dark',p,2)
    # Face: raised cheeks and a small softly rounded muzzle.
    sphere('Muzzle_left',(-0.115,0.47,0.505),(0.245,0.19,0.16),'cream',p,2)
    sphere('Muzzle_right',(0.115,0.47,0.505),(0.245,0.19,0.16),'cream',p,2)
    sphere('Muzzle_bridge',(0,0.57,0.54),(0.19,0.14,0.13),'cream',p,2)
    # Eyes sit high enough to read at icon scale.
    sphere('Eye_left',(-0.245,0.80,0.492),(0.075,0.09,0.055),'eye',p,2)
    sphere('Eye_right',(0.245,0.80,0.492),(0.075,0.09,0.055),'eye',p,2)
    sphere('Eye_glint_left',(-0.265,0.835,0.540),(0.024,0.028,0.016),'white',p,1)
    sphere('Eye_glint_right',(0.225,0.835,0.540),(0.024,0.028,0.016),'white',p,1)
    sphere('Nose',(0,0.595,0.675),(0.092,0.066,0.054),'nose',p,2)
    # Gentle curved smile.
    tube_mesh([(-0.12,0.405,0.625),(-0.075,0.37,0.65),(0,0.36,0.66),(0.075,0.37,0.65),(0.12,0.405,0.625)],0.012,10,'Smile','fur_dark',p)
    # Cozy red knitted scarf: collar, front drape and knot.
    tor=trimesh.creation.torus(major_radius=0.49, minor_radius=0.105, major_sections=24, minor_sections=6)
    tor.apply_transform(trimesh.transformations.rotation_matrix(math.pi/2,(1,0,0)))
    tor.apply_translation((0,0.105,0.02))
    p.append(Part('Scarf_wrap',tor,'scarf_red'))
    sphere('Scarf_knot',(0.02,0.10,0.535),(0.19,0.14,0.10),'scarf_light',p,2)
    # Two short, plush scarf ends falling over the chest.
    sphere('Scarf_tail_left',(-0.17,-0.18,0.49),(0.135,0.34,0.09),'scarf_red',p,2,(-0.12,(0,0,1)))
    sphere('Scarf_tail_right',(0.16,-0.24,0.50),(0.13,0.30,0.09),'scarf_light',p,2,(0.17,(0,0,1)))
    # A little gold snow-star brooch makes the silhouette festive.
    sphere('Scarf_brooch',(0.02,0.10,0.635),(0.075,0.075,0.035),'gold',p,2)
    # Subtle soft-fur tufts at the crown and a few stitch-like accents on belly.
    for x in [-0.15,0.15]:
        tube_mesh([(x,-0.57,0.448),(x+0.018,-0.61,0.466),(x,-0.65,0.47)],0.009,8,'Belly_stitch','cream',p)


def make_candy_path():
    pts=[]
    # Vertical shaft with a smooth quarter-turn hook curling left.
    for y in np.linspace(-1.40,0.38,112): pts.append((0.0,float(y),0.0))
    for a in np.linspace(0,math.pi/2,56)[1:]:
        pts.append((-0.48+0.48*math.cos(float(a)),0.38+0.48*math.sin(float(a)),0.0))
    return np.asarray(pts)

def candy_tube_base(points, radius=0.165, sides=18):
    pts=np.asarray(points)
    seg=np.linalg.norm(np.diff(pts,axis=0),axis=1)
    cum=np.concatenate([[0],np.cumsum(seg)])
    total=cum[-1]
    samples=np.linspace(0,total,80)
    pp=np.column_stack([np.interp(samples,cum,pts[:,k]) for k in range(3)])
    verts=[]; faces=[]
    for i,pt in enumerate(pp):
        tangent=pp[min(i+1,len(pp)-1)]-pp[max(i-1,0)]
        tangent=tangent/(np.linalg.norm(tangent)+1e-9)
        n=np.array([-tangent[1],tangent[0],0.0]); n=n/(np.linalg.norm(n)+1e-9)
        b=np.cross(tangent,n); b=b/(np.linalg.norm(b)+1e-9)
        for j in range(sides):
            theta=2*math.pi*j/sides
            verts.append(pt+radius*math.cos(theta)*n+radius*math.sin(theta)*b)
    for i in range(len(pp)-1):
        for j in range(sides):
            a=i*sides+j; b0=i*sides+(j+1)%sides
            c=(i+1)*sides+(j+1)%sides; d=(i+1)*sides+j
            faces.extend([[a,b0,c],[a,c,d]])
    mesh=trimesh.Trimesh(vertices=np.asarray(verts),faces=np.asarray(faces),process=False)
    mesh.fix_normals()
    return mesh

def helical_stripe_mesh(points, radius=0.168, pitch=0.46, width=0.18, along=90, across=5):
    pts=np.asarray(points)
    seg=np.linalg.norm(np.diff(pts,axis=0),axis=1)
    cum=np.concatenate([[0],np.cumsum(seg)])
    total=cum[-1]
    # Surface coordinates (s, r*theta): the ribbon is a true continuous helical strip.
    slope=radius*2*math.pi/pitch
    norm=math.sqrt(1+slope*slope)
    along_shift=-slope/norm
    angle_shift=1.0/(norm*radius)
    verts=[]; faces=[]
    for i in range(along):
        s=0.012+(total-0.024)*i/(along-1)
        theta=2*math.pi*s/pitch
        for j in range(across):
            u=-width*0.5+width*j/(across-1)
            ss=float(np.clip(s+along_shift*u,0,total))
            th=theta+angle_shift*u
            center=np.array([np.interp(ss,cum,pts[:,k]) for k in range(3)])
            idx=min(max(1,int(np.searchsorted(cum,ss))),len(pts)-2)
            tangent=pts[idx+1]-pts[idx-1]; tangent=tangent/(np.linalg.norm(tangent)+1e-9)
            n=np.array([-tangent[1],tangent[0],0.0]); n=n/(np.linalg.norm(n)+1e-9)
            b=np.cross(tangent,n); b=b/(np.linalg.norm(b)+1e-9)
            verts.append(center+(radius+0.002)*(math.cos(th)*n+math.sin(th)*b))
    for i in range(along-1):
        for j in range(across-1):
            a=i*across+j; b0=a+1; c=(i+1)*across+j+1; d=(i+1)*across+j
            faces.extend([[a,b0,c],[a,c,d]])
    mesh=trimesh.Trimesh(vertices=np.asarray(verts),faces=np.asarray(faces),process=False)
    mesh.fix_normals()
    return mesh

def add_candy():
    p=parts_candy
    path=make_candy_path()
    p.append(Part('Smooth_ivory_candy_body',candy_tube_base(path),'candy_white'))
    p.append(Part('Continuous_diagonal_red_ribbon',helical_stripe_mesh(path),'candy_red'))
    # Smooth ivory end caps and a restrained glossy highlight.
    sphere('Rounded_lower_tip',(0,-1.40,0),(0.164,0.164,0.164),'candy_white',p,2)
    sphere('Rounded_hook_tip',(-0.48,0.86,0),(0.164,0.164,0.164),'candy_white',p,2)
    hi=[]
    for k in range(20,148,4):
        pt=path[k]
        hi.append((pt[0]+0.100,pt[1]+0.012,0.132))
    tube_mesh(hi,0.008,8,'Glazed_highlight','shine',p)


def write_mtl(path):
    with open(path,'w',encoding='utf-8') as f:
        f.write('# The Last Gift — packing item materials\n')
        for name,(kd,ka,ks,ns) in MATERIALS.items():
            f.write(f'newmtl {name}\n')
            f.write('Ka %.4f %.4f %.4f\n'%ka)
            f.write('Kd %.4f %.4f %.4f\n'%kd)
            f.write('Ks %.4f %.4f %.4f\n'%((ks,ks,ks)))
            f.write(f'Ns {ns:.1f}\n')
            f.write('illum 2\n')
            f.write('d 1.0\n\n')

def write_obj(path, mtl_name, parts):
    with open(path,'w',encoding='utf-8') as f:
        f.write('# The Last Gift — editable smooth 3D packing-item model\n')
        f.write(f'mtllib {mtl_name}\n')
        v_offset=1
        for part in parts:
            m=part.mesh.copy()
            if not m.is_winding_consistent: m.fix_normals()
            verts=np.asarray(m.vertices)
            f.write(f'\no {part.name}\nusemtl {part.material}\ns 1\n')
            for v in verts: f.write('v %.3f %.3f %.3f\n'%tuple(v))
            for tri in np.asarray(m.faces):
                ids=[int(x)+v_offset for x in tri]
                f.write('f '+' '.join(str(a) for a in ids)+'\n')
            v_offset+=len(verts)
    write_mtl(os.path.join(os.path.dirname(path),mtl_name))

# VTK rendering helpers: each mesh part gets its own PBR-ish shaded actor.
def trimesh_to_polydata(mesh):
    points=vtk.vtkPoints()
    points.SetData(numpy_support.numpy_to_vtk(np.asarray(mesh.vertices,dtype=np.float32),deep=True))
    cells=vtk.vtkCellArray()
    for tri in np.asarray(mesh.faces,dtype=np.int64):
        cells.InsertNextCell(3)
        for idx in tri: cells.InsertCellPoint(int(idx))
    poly=vtk.vtkPolyData(); poly.SetPoints(points); poly.SetPolys(cells)
    normals=vtk.vtkPolyDataNormals(); normals.SetInputData(poly); normals.ConsistencyOn(); normals.SplittingOff(); normals.ComputePointNormalsOn(); normals.Update()
    return normals.GetOutput()

def add_actor(renderer, mesh, mat):
    poly=trimesh_to_polydata(mesh)
    mapper=vtk.vtkPolyDataMapper(); mapper.SetInputData(poly)
    actor=vtk.vtkActor(); actor.SetMapper(mapper)
    kd,ka,ks,ns=MATERIALS[mat]
    prop=actor.GetProperty()
    prop.SetColor(*kd); prop.SetAmbient(0.25); prop.SetDiffuse(0.78)
    prop.SetSpecular(ks); prop.SetSpecularPower(ns); prop.SetInterpolationToPhong()
    prop.SetOpacity(1.0)
    renderer.AddActor(actor)

def render(parts, target, parallel_scale, view_dir=(2.2,2.7,9.0), size=1024):
    renderer=vtk.vtkRenderer(); renderer.SetBackground(0.0,0.0,0.0); renderer.SetBackgroundAlpha(0.0)
    renderer.SetUseDepthPeeling(1); renderer.SetMaximumNumberOfPeels(8); renderer.SetOcclusionRatio(0.1)
    for part in parts: add_actor(renderer,part.mesh,part.material)
    # Balanced key/fill/rim lights make rounded forms legible at thumbnail size.
    for pos,intensity in [((4.5,6.0,7.0),0.92),((-4.0,2.0,4.0),0.46),((0.0,3.0,-5.0),0.72)]:
        light=vtk.vtkLight(); light.SetLightTypeToSceneLight(); light.SetPosition(*pos); light.SetFocalPoint(0,0,0); light.SetIntensity(intensity); renderer.AddLight(light)
    camera=vtk.vtkCamera(); camera.SetFocalPoint(0,0,0); camera.SetPosition(*view_dir); camera.SetViewUp(0,1,0); camera.ParallelProjectionOn(); camera.SetParallelScale(parallel_scale)
    renderer.SetActiveCamera(camera)
    window=vtk.vtkRenderWindow(); window.SetOffScreenRendering(1); window.SetAlphaBitPlanes(1); window.SetMultiSamples(8); window.SetSize(size,size); window.AddRenderer(renderer); window.SetShowWindow(False)
    renderer.ResetCameraClippingRange()
    window.Render()
    capture=vtk.vtkWindowToImageFilter(); capture.SetInput(window); capture.SetInputBufferTypeToRGBA(); capture.ReadFrontBufferOff(); capture.Update()
    writer=vtk.vtkPNGWriter(); writer.SetFileName(target); writer.SetInputConnection(capture.GetOutputPort()); writer.Write()
    window.Finalize()

def polish_png(path, outpath, crop=True, shadow=True):
    im=Image.open(path).convert('RGBA')
    a=im.getchannel('A')
    # Discard almost-zero edge noise, preserving antialiasing with a gentle alpha ramp.
    alpha=np.asarray(a).copy()
    alpha[alpha<3]=0
    im.putalpha(Image.fromarray(alpha,'L'))
    bbox=im.getbbox()
    if crop and bbox:
        pad=46
        bbox=(max(0,bbox[0]-pad),max(0,bbox[1]-pad),min(im.width,bbox[2]+pad),min(im.height,bbox[3]+pad))
        im=im.crop(bbox)
    # Center crop on a transparent square canvas for consistent sprite framing.
    side=max(im.size)
    canvas=Image.new('RGBA',(side,side),(0,0,0,0))
    canvas.alpha_composite(im,((side-im.width)//2,(side-im.height)//2))
    if shadow:
        # Very soft translucent contact shadow beneath the item, kept separate from the silhouette.
        sh=Image.new('RGBA',(side,side),(0,0,0,0))
        from PIL import ImageDraw
        d=ImageDraw.Draw(sh)
        d.ellipse((side*.27,side*.82,side*.75,side*.91),fill=(53,34,24,65))
        sh=sh.filter(ImageFilter.GaussianBlur(max(4,int(side*.025))))
        canvas=Image.alpha_composite(sh,canvas)
    canvas=canvas.resize((192,192),Image.Resampling.LANCZOS)
    # Keep smooth alpha; compress with optimized RGBA.
    canvas.save(outpath,format='PNG',optimize=True,compress_level=9)

add_bear(); add_candy()
write_obj(os.path.join(OUT,'Bear.obj'),'Bear.mtl',parts_bear)
write_obj(os.path.join(OUT,'CandyCane.obj'),'CandyCane.mtl',parts_candy)
render(parts_bear,os.path.join(OUT,'Bear_raw.png'),1.92,(2.8,2.5,8.8),1152)
render(parts_candy,os.path.join(OUT,'CandyCane_raw.png'),1.88,(2.1,2.8,8.8),1152)
polish_png(os.path.join(OUT,'Bear_raw.png'),os.path.join(OUT,'Bear_Render.png'))
polish_png(os.path.join(OUT,'CandyCane_raw.png'),os.path.join(OUT,'CandyCane_Render.png'))
os.remove(os.path.join(OUT,'Bear_raw.png')); os.remove(os.path.join(OUT,'CandyCane_raw.png'))

# Generate a useful source file describing deterministic geometry construction and export.
readme="# The Last Gift — Bear & Candy Cane packing models\n\n## Source and generated exports\n\n- `generate_models.py` — editable offline source that builds both 3D mesh models and transparent icon renders. It is an authoring utility only; it is never called by the game.\n- `Bear.mtl` / `CandyCane.mtl` — source material definitions.\n- `Bear_Render.png.meta` / `CandyCane_Render.png.meta` — Unity Sprite import settings for the PNG renders generated by the script.\n- The generated `Bear.obj`, `CandyCane.obj`, `Bear_Render.png` and `CandyCane_Render.png` are written into this folder.\n\n## Generate the exports\n\nRun in an offline Python environment with `numpy`, `trimesh`, `Pillow` and `vtk` installed:\n\n```bash\npython generate_models.py\n```\n\nThe script writes static OBJ/MTL model files and 192×192 RGBA preview PNGs into this same folder. This is an external authoring step; no Python or procedural model generation runs during gameplay.\n\n## Existing game items\n\nBoth items already exist in the project. `Bear` uses its existing 2×2 footprint; `CandyCane` uses its existing L-shaped 3-cell footprint. Existing ScriptableObject identifiers, item names and footprints are unchanged. No new gameplay items have been added.\n\n## Integration limitation\n\nThe current packing view is 2D (`GiftPieceView` / `SpriteRenderer`). Known item illustrations are drawn by `GiftIllustrationFactory`. The models and renders are therefore supplied as separate art resources, not connected to the in-game view. The task scope explicitly excludes scripts, scenes, prefabs and item-definition changes; a later UI/code integration is needed to replace the current runtime illustrations with the PNGs or to introduce direct 3D presentation.\n\nThe meshes are static source assets after export. No model geometry is generated during a game session.\n"

open(os.path.join(OUT,'README.md'),'w',encoding='utf-8').write(readme)

# Validate model bounds, mesh stats, png alpha, and export sizes.
report={}
for name,parts in [('Bear',parts_bear),('CandyCane',parts_candy)]:
    verts=sum(len(p.mesh.vertices) for p in parts); faces=sum(len(p.mesh.faces) for p in parts)
    bounds=np.array([p.mesh.bounds for p in parts])
    report[name]={'parts':len(parts),'vertices':int(verts),'triangles':int(faces),'bounds_min':np.min(bounds[:,0,:],axis=0).round(3).tolist(),'bounds_max':np.max(bounds[:,1,:],axis=0).round(3).tolist()}
for n in ['Bear_Render.png','CandyCane_Render.png']:
    img=Image.open(os.path.join(OUT,n)).convert('RGBA'); ar=np.array(img.getchannel('A'))
    report[n]={'size':img.size,'transparent_pixels':int((ar==0).sum()),'opaque_pixels':int((ar==255).sum()),'alpha_levels':int(len(np.unique(ar)))}
for n in os.listdir(OUT):
    report.setdefault('files',{})[n]=os.path.getsize(os.path.join(OUT,n))
print(json.dumps(report,indent=2))
