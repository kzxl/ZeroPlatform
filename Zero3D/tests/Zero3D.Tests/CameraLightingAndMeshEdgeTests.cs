using System;
using System.Text;
using Xunit;
using Zero3D.Camera;
using Zero3D.IO;
using Zero3D.Lighting;
using Zero3D.Materials;
using Zero3D.Math;
using Zero3D.Mesh;
using Zero3D.Rendering;
using Zero3D.Scene;

namespace Zero3D.Tests;

public class CameraLightingAndMeshEdgeTests
{
    [Fact] public void CameraProducesFiniteViewProjection() { var c = new Camera3D { Position = new Vec3(0,0,10), Target = Vec3.Zero }; Assert.False(float.IsNaN(c.GetViewProjectionMatrix().M11)); }
    [Fact] public void CameraCenterRayFacesTarget() { var c = new Camera3D { Position = new Vec3(0,0,10), Target = Vec3.Zero }; Assert.Equal(-1f,c.ScreenPointToRay(50,50,100,100).Direction.Z,2); }
    [Fact] public void CameraAcceptsNonSquareAspect() { var c = new Camera3D { Position = new Vec3(0,0,10), Target = Vec3.Zero, AspectRatio = 2 }; Assert.False(float.IsNaN(c.GetProjectionMatrix().M11)); }
    [Fact] public void CameraNearFarFrustumRejectsBehind() { var c = new Camera3D { Position = new Vec3(0,0,10), Target = Vec3.Zero }; Assert.False(c.IsInFrustum(new Aabb3D(new Vec3(-1,-1,20),new Vec3(1,1,22)))); }
    [Fact] public void OrbitControllerUpdatesCameraPosition() { var o = new OrbitCameraController(Vec3.Zero,10,0,0); var c=new Camera3D(); o.UpdateCamera(c); Assert.Equal(10f,c.Position.Z,2); }
    [Fact] public void OrbitControllerClampsDistance() { var o=new OrbitCameraController(Vec3.Zero,10,0,0); o.Zoom(100000); Assert.True(o.Distance>0); }
    [Fact] public void FlyControllerMovesForward() { var f=new FlyCameraController(Vec3.Zero,0,0); f.Move(1,0,0,0.1f); var c=new Camera3D(); f.UpdateCamera(c); Assert.True(c.Position.Z<0); }
    [Fact] public void FlyControllerPitchRemainsFinite() { var f=new FlyCameraController(Vec3.Zero,0,0); f.Look(0,100000); var c=new Camera3D(); f.UpdateCamera(c); Assert.InRange(f.PitchDegrees,-89f,89f); Assert.False(float.IsNaN(c.Target.Y)); }
    [Fact] public void BoxIndicesReferenceVertices() { var m=MeshPrimitives.CreateBox(2,3,4); Assert.Equal(36,m.Indices.Count); Assert.All(m.Indices,i=>Assert.InRange(i,0,m.Vertices.Count-1)); }
    [Fact] public void SphereHasTriangles() { var m=MeshPrimitives.CreateSphere(1,8,6); Assert.True(m.TriangleCount>0); }
    [Fact] public void ObjLoaderReadsTriangle() { var m=ObjLoader.LoadMesh("v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3"); Assert.Equal(1,m.TriangleCount); }
    [Fact] public void ObjLoaderMalformedInputDoesNotThrow() { var m=ObjLoader.LoadMesh("# empty\nf 1 2 3"); Assert.NotNull(m); }
    [Fact] public void StlLoaderRoundTripsMesh() { var mesh=MeshPrimitives.CreateCube(2); Assert.Equal(mesh.TriangleCount,StlLoader.LoadBinary(StlLoader.SaveToBinary(mesh)).TriangleCount); }
    [Fact] public void PlyLoaderReadsMinimalAscii() { var s="ply\nformat ascii 1.0\nelement vertex 3\nproperty float x\nproperty float y\nproperty float z\nelement face 1\nproperty list uchar int vertex_indices\nend_header\n0 0 0\n1 0 0\n0 1 0\n3 0 1 2\n"; Assert.Equal(1,PlyLoader.LoadMesh(Encoding.ASCII.GetBytes(s)).TriangleCount); }
    [Fact] public void ScenePropagatesParentTransform() { var p=new SceneNode { LocalTransform=Mat4.CreateTranslation(2,0,0) }; var ch=new SceneNode { LocalTransform=Mat4.CreateTranslation(0,3,0) }; p.AddChild(ch); var s=new Scene3D(); s.Root.AddChild(p); s.Update(); Assert.Equal(2f,ch.WorldTransform.Translation.X,2); Assert.Equal(3f,ch.WorldTransform.Translation.Y,2); }
    [Fact] public void RasterizerRendersSmallFramebuffer() { var s=new Scene3D(); s.Camera.Position=new Vec3(0,0,30); s.Camera.Target=Vec3.Zero; s.Root.AddChild(new SceneNode { Mesh=MeshPrimitives.CreateCube(5), Material=new Material3D { Albedo=ColorRgb.Red } }); var r=new SoftwareRasterizer(24,24); r.Render(s); Assert.Equal(24*24*4,r.GetPixelBytes().Length); }
}
