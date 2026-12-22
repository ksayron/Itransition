// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

const ask = document.getElementById("ask");
const answer = document.getElementById("answer");

ask.onsubmit = async event => {
    event.preventDefault();
    const response = await fetch(ask.action, { method: "POST", body: new FormData(ask) });
    answer.textContent = response.ok ? await response.text() : "Please try again.";
};
