const inputs = document.querySelectorAll(".input");

function focusFunc() {
  const parent = this.parentNode;
  parent.classList.add("focus");
}

function blurFunc() {
  const parent = this.parentNode;
  if (this.value.trim() === "") {
    parent.classList.remove("focus");
  }
}

inputs.forEach((input) => {
  if (input.value && input.value.trim() !== "") {
    input.parentNode.classList.add("focus");
  }
  input.addEventListener("focus", focusFunc);
  input.addEventListener("blur", blurFunc);
});
