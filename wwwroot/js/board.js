const box = document.getElementById("board");
const boardId = box.dataset.id;
const statusText = document.getElementById("status");

// canvas
const stage = new Konva.Stage({
  container: "board",
  width: box.clientWidth,
  height: box.clientHeight,
});
const layer = new Konva.Layer();
stage.add(layer);

window.addEventListener("resize", () => {
  stage.size({ width: box.clientWidth, height: box.clientHeight });
});

let tool = "pen";
let drawing = null; // { shape, node, start } while the mouse is down

// turns our shape object into a Konva object
function createNode(shape) {
  const common = {
    id: shape.id,
    x: shape.x,
    y: shape.y,
    draggable: tool === "move",
  };
  const outline = {
    ...common,
    stroke: shape.color,
    strokeWidth: 3,
    hitStrokeWidth: 20,
  };

  if (shape.type === "rectangle")
    return new Konva.Rect({
      ...outline,
      width: shape.width,
      height: shape.height,
    });
  if (shape.type === "circle")
    return new Konva.Circle({ ...outline, radius: shape.radius });
  if (shape.type === "text")
    return new Konva.Text({
      ...common,
      text: shape.text,
      fill: shape.color,
      fontSize: 24,
    });
  return new Konva.Line({
    ...outline,
    points: shape.points,
    lineCap: "round",
    lineJoin: "round",
  });
}

function showShape(shape) {
  layer.findOne("#" + shape.id)?.destroy();
  const node = createNode(shape);
  node.on("dragend", () => send("MoveShape", shape.id, node.x(), node.y()));
  layer.add(node);
  return node;
}

// SignalR
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/boardHub")
  .withAutomaticReconnect()
  .build();

// shape is null if it was removed
connection.on("ElementChanged", (id, shape) => {
  layer.findOne("#" + id)?.destroy();
  if (shape) showShape(shape);
  updateButtons();
});

async function send(method, ...args) {
  try {
    await connection.invoke(method, boardId, ...args);
    await updateButtons();
  } catch (error) {
    console.error(error);
    alert("Could not save the change. Please reload the page.");
  }
}

async function join() {
  const shapes = await connection.invoke("JoinBoard", boardId);
  layer.destroyChildren();
  shapes.forEach(showShape);
  await updateButtons();
  statusText.textContent = "Connected";
}

async function updateButtons() {
  const info = await connection.invoke("GetUndoInfo", boardId);
  setButton("undo", "Undo", info.undo);
  setButton("redo", "Redo", info.redo);
}

function setButton(id, word, title) {
  const button = document.getElementById(id);
  button.disabled = !title;
  button.textContent = title ? word + ": " + title : word;
}

connection.onreconnecting(() => (statusText.textContent = "Reconnecting..."));
connection.onreconnected(join);
connection
  .start()
  .then(join)
  .catch((error) => {
    console.error(error);
    statusText.textContent = "Could not connect";
  });

// mouse and touch
stage.on("pointerdown", (event) => {
  if (connection.state !== "Connected" || tool === "move") return;

  if (tool === "eraser") {
    if (event.target !== stage) {
      const id = event.target.id();
      event.target.destroy();
      send("DeleteShape", id);
    }
    return;
  }

  const p = stage.getPointerPosition();
  const shape = {
    id: crypto.randomUUID(),
    type: tool,
    x: p.x,
    y: p.y,
    points: null,
    width: 0,
    height: 0,
    radius: 0,
    text: null,
    color: document.getElementById("color").value,
  };

  if (tool === "text") {
    shape.text = prompt("Enter text:")?.trim();
    if (shape.text) {
      showShape(shape);
      send("AddShape", shape);
    }
    return;
  }

  if (tool === "pen") shape.points = [0, 0];
  drawing = { shape: shape, node: showShape(shape), start: p };
});

stage.on("pointermove", () => {
  if (!drawing) return;
  const p = stage.getPointerPosition();
  const { shape, node, start } = drawing;
  const dx = p.x - start.x;
  const dy = p.y - start.y;

  if (shape.type === "pen") shape.points = shape.points.concat([dx, dy]);
  if (shape.type === "circle") shape.radius = Math.hypot(dx, dy);
  if (shape.type === "rectangle") {
    shape.x = Math.min(start.x, p.x);
    shape.y = Math.min(start.y, p.y);
    shape.width = Math.abs(dx);
    shape.height = Math.abs(dy);
  }
  node.setAttrs(createNode(shape).getAttrs());
});

window.addEventListener("pointerup", () => {
  if (!drawing) return;
  const { shape, node } = drawing;
  drawing = null;

  // ignore a click without dragging
  const empty =
    (shape.type === "pen" && shape.points.length < 4) ||
    (shape.type === "circle" && shape.radius < 3) ||
    (shape.type === "rectangle" && shape.width < 3 && shape.height < 3);

  if (empty) node.destroy();
  else send("AddShape", shape);
});

// buttons
document.querySelectorAll("#tools button").forEach((button) => {
  button.addEventListener("click", () => {
    document.querySelector("#tools .active").classList.remove("active");
    button.classList.add("active");
    tool = button.dataset.tool;
    layer.getChildren().forEach((node) => node.draggable(tool === "move"));
  });
});

document.getElementById("undo").addEventListener("click", () => send("Undo"));
document.getElementById("redo").addEventListener("click", () => send("Redo"));
