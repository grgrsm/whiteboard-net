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

let tool = "pen";
let erasing = false; // true while the eraser is held down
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
      fill: "transparent",
      fillEnabled: fillsArea(), // grab or erase by the inside
    });
  if (shape.type === "circle")
    return new Konva.Circle({
      ...outline,
      radius: shape.radius,
      fill: "transparent",
      fillEnabled: fillsArea(),
    });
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
  // show that the shape can be dragged
  node.on("mouseenter", () => {
    if (tool === "move") stage.container().style.cursor = "move";
  });
  node.on("mouseleave", () => setCursor());
  layer.add(node);
  return node;
}

// with these tools the inside of rectangles and circles counts too
function fillsArea() {
  return tool === "move" || tool === "eraser";
}

let lastErasePoint = null;

// erases along the whole way of the pointer, so fast moves do not skip shapes
function erase() {
  const end = stage.getPointerPosition();
  const start = lastErasePoint || end;
  lastErasePoint = end;

  const steps =
    Math.ceil(Math.hypot(end.x - start.x, end.y - start.y) / 10) || 1;
  for (let i = 1; i <= steps; i++) {
    eraseAt({
      x: start.x + ((end.x - start.x) * i) / steps,
      y: start.y + ((end.y - start.y) * i) / steps,
    });
  }
}

// checks the center and two rings of points inside the eraser circle
function eraseAt(center) {
  [0, 20 / 2, 20].forEach((radius) => {
    const count = radius === 0 ? 1 : 8;
    for (let i = 0; i < count; i++) {
      const angle = (2 * Math.PI * i) / count;
      const node = stage.getIntersection({
        x: center.x + radius * Math.cos(angle),
        y: center.y + radius * Math.sin(angle),
      });
      if (!node || !node.id()) continue;

      const id = node.id();
      node.destroy();
      layer.draw(); // so the same shape is not found again
      send("DeleteShape", id);
    }
  });
}

// a circle that shows the size of the eraser
const eraserCursor =
  `url('data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" width="42" height="42">` +
  `<circle cx="21" cy="21" r="20" fill="white" fill-opacity="0.5" stroke="black"/></svg>') 21 21, cell`;

function setCursor() {
  const cursors = {
    move: "default",
    hand: "grab",
    text: "text",
    eraser: eraserCursor,
  };
  stage.container().style.cursor = cursors[tool] || "crosshair";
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
  saveThumbnail();
});

async function send(method, ...args) {
  try {
    await connection.invoke(method, boardId, ...args);
    await updateButtons();
  } catch (error) {
    console.error(error);
    statusText.textContent = "Could not save. Please reload the page.";
  }
}

async function join() {
  const shapes = await connection.invoke("JoinBoard", boardId);
  layer.destroyChildren();
  shapes.forEach(showShape);
  const history = await connection.invoke("GetHistory", boardId);
  document.getElementById("history").replaceChildren();
  history.forEach(addHistory);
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

// combined history of all users, newest first
function addHistory(message) {
  const item = document.createElement("li");
  item.textContent = message;
  document.getElementById("history").prepend(item);
}

connection.on("HistoryAdded", addHistory);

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
  if (connection.state !== "Connected" || tool === "move" || tool === "hand")
    return;

  if (tool === "eraser") {
    erasing = true;
    lastErasePoint = null;
    erase();
    return;
  }

  const p = stage.getRelativePointerPosition();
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
    event.evt.preventDefault(); // keeps the focus in the input
    askText(shape);
    return;
  }

  if (tool === "pen") shape.points = [0, 0];
  drawing = { shape: shape, node: showShape(shape), start: p };
});

stage.on("pointermove", () => {
  if (erasing) erase();
  if (!drawing) return;
  const p = stage.getRelativePointerPosition();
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

new ResizeObserver(() => {
  stage.size({ width: box.clientWidth, height: box.clientHeight });
}).observe(box);

// buttons
document.querySelectorAll("#tools .tool").forEach((button) => {
  button.addEventListener("click", () => {
    document.querySelector("#tools .active").classList.remove("active");
    button.classList.add("active");
    tool = button.dataset.tool;
    stage.draggable(tool === "hand");
    layer.getChildren().forEach((node) => {
      node.draggable(tool === "move");
      if (node.className === "Rect" || node.className === "Circle")
        node.fillEnabled(fillsArea());
    });
    layer.draw(); // update the clickable areas right away
    setCursor();
  });
});

document.getElementById("undo").addEventListener("click", () => send("Undo"));
document.getElementById("redo").addEventListener("click", () => send("Redo"));
stage.on("wheel", (event) => {
  event.evt.preventDefault();

  const pointer = stage.getPointerPosition();
  const oldScale = stage.scaleX();
  const factor = event.evt.deltaY < 0 ? 1.1 : 1 / 1.1;
  const scale = Math.min(5, Math.max(0.2, oldScale * factor));

  // keep the point under the mouse in place
  stage.position({
    x: pointer.x - ((pointer.x - stage.x()) / oldScale) * scale,
    y: pointer.y - ((pointer.y - stage.y()) / oldScale) * scale,
  });
  stage.scale({ x: scale, y: scale });
  showZoom();
});

document.getElementById("resetView").addEventListener("click", () => {
  stage.position({ x: 0, y: 0 });
  stage.scale({ x: 1, y: 1 });
  showZoom();
});

function showZoom() {
  document.getElementById("zoom").textContent =
    Math.round(stage.scaleX() * 100) + "%";
}

// color swatches
document.querySelectorAll(".swatch").forEach((swatch) => {
  swatch.addEventListener("click", () => {
    document.getElementById("color").value = swatch.dataset.color;
  });
});

// Makes a JPEG of everything on the board (not only the visible part).
// Returns null if the board is empty.
function boardImage(maxSize) {
  if (!layer.hasChildren()) return null;

  const temp = new Konva.Stage({
    container: document.createElement("div"),
    width: 1,
    height: 1,
  });
  const tempLayer = new Konva.Layer();
  temp.add(tempLayer);
  layer.getChildren().forEach((node) => tempLayer.add(node.clone()));

  const box = tempLayer.getClientRect();
  const area = {
    x: box.x - 20,
    y: box.y - 20,
    width: box.width + 40,
    height: box.height + 40,
  };

  // JPEG has no transparency, so add a white background
  const background = new Konva.Rect({ ...area, fill: "white" });
  tempLayer.add(background);
  background.moveToBottom();

  // the temporary stage must cover the area, also with negative coordinates
  temp.size({ width: area.width, height: area.height });
  temp.position({ x: -area.x, y: -area.y });

  const url = temp.toDataURL({
    x: 0,
    y: 0,
    width: area.width,
    height: area.height,
    mimeType: "image/jpeg",
    quality: 0.85,
    pixelRatio: Math.min(1, maxSize / Math.max(area.width, area.height)),
  });
  temp.destroy();
  return url;
}

// waits a moment, so many quick changes give one upload
let thumbnailTimer;
function saveThumbnail() {
  clearTimeout(thumbnailTimer);
  thumbnailTimer = setTimeout(() => {
    connection
      .invoke("SaveThumbnail", boardId, boardImage(320))
      .catch(console.error);
  }, 500);
}

document.getElementById("export").addEventListener("click", () => {
  const url = boardImage(4000);
  if (!url) {
    statusText.textContent = "Draw something first.";
    return;
  }
  const link = document.createElement("a");
  link.href = url;
  link.download = box.dataset.name + ".jpg";
  link.click();
});

// the mouse was released: save the new shape
window.addEventListener("pointerup", () => {
  erasing = false;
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

// text input window (instead of the browser popup)
const textDialog = document.getElementById("textDialog");
const textInput = document.getElementById("textInput");
let pendingText = null;

function askText(shape) {
  pendingText = shape;
  textInput.value = "";
  textDialog.showModal();
}

document.getElementById("textForm").addEventListener("submit", () => {
  const text = textInput.value.trim();
  if (!text) return;

  pendingText.text = text;
  showShape(pendingText);
  send("AddShape", pendingText);
});

document
  .getElementById("textCancel")
  .addEventListener("click", () => textDialog.close());
