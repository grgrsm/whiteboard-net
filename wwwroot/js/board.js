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

function createLine(points, color) {
  const line = new Konva.Line({
    points: points,
    stroke: color,
    strokeWidth: 3,
    lineCap: "round",
    lineJoin: "round",
  });
  layer.add(line);
  return line;
}

// SignalR
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/boardHub")
  .withAutomaticReconnect()
  .build();

connection.on("LineDrawn", (line) => createLine(line.points, line.color));

async function join() {
  await connection.invoke("JoinBoard", boardId);
  statusText.textContent = "Connected";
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
  currentLine = createLine([p.x, p.y], document.getElementById("color").value);
});

stage.on("pointermove", () => {
  if (!currentLine) return;
  const p = stage.getPointerPosition();
  currentLine.points(currentLine.points().concat([p.x, p.y]));
});

window.addEventListener("pointerup", () => {
  if (!currentLine) return;
  const line = { points: currentLine.points(), color: currentLine.stroke() };
  currentLine = null;

  if (connection.state === "Connected") {
    connection.invoke("DrawLine", boardId, line).catch(console.error);
  }
});
