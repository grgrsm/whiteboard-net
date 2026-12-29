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

function createLine(id, points, color) {
  const line = new Konva.Line({
    id: id,
    points: points,
    stroke: color,
    strokeWidth: 3,
    lineCap: "round",
    lineJoin: "round",
  });
  layer.add(line);
  return line;
}
function showLine(line) {
  // do not add the same line twice
  if (!layer.findOne("#" + line.id))
    createLine(line.id, line.points, line.color);
}
// SignalR
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/boardHub")
  .withAutomaticReconnect()
  .build();

connection.on("LineDrawn", showLine);
// sent after undo and redo; line is null if it was removed
connection.on("ElementChanged", (id, line) => {
  layer.findOne("#" + id)?.destroy();
  if (line) showLine(line);
  updateButtons();
});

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

document
  .getElementById("undo")
  .addEventListener("click", () => connection.invoke("Undo", boardId));
document
  .getElementById("redo")
  .addEventListener("click", () => connection.invoke("Redo", boardId));
async function join() {
  const lines = await connection.invoke("JoinBoard", boardId);
  lines.forEach(showLine);
  await updateButtons();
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

// drawing
let currentLine = null;

stage.on("pointerdown", () => {
  const p = stage.getPointerPosition();
  currentLine = createLine(
    crypto.randomUUID(),
    [p.x, p.y],
    document.getElementById("color").value,
  );
});

stage.on("pointermove", () => {
  if (!currentLine) return;
  const p = stage.getPointerPosition();
  currentLine.points(currentLine.points().concat([p.x, p.y]));
});

window.addEventListener("pointerup", () => {
  if (!currentLine) return;
  const line = {
    id: currentLine.id(),
    points: currentLine.points(),
    color: currentLine.stroke(),
  };
  currentLine = null;

  if (connection.state === "Connected") {
    connection
      .invoke("DrawLine", boardId, line)
      .then(updateButtons)
      .catch(console.error);
  }
});
