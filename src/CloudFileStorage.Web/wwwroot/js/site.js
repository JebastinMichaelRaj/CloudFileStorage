// Drag-and-drop upload with progress, client-side search and sort.
// No frameworks required; keeps the page self-contained.

(function () {
    const dropZone = document.getElementById("dropZone");
    const fileInput = document.getElementById("fileInput");
    const uploadForm = document.getElementById("uploadForm");
    const progressWrap = document.getElementById("progressWrap");
    const progressBar = document.getElementById("uploadProgress");
    const progressLabel = document.getElementById("progressLabel");

    if (dropZone && fileInput && uploadForm) {
        dropZone.addEventListener("click", () => fileInput.click());

        ["dragenter", "dragover"].forEach(evt =>
            dropZone.addEventListener(evt, (e) => {
                e.preventDefault();
                dropZone.classList.add("dragover");
            })
        );
        ["dragleave", "drop"].forEach(evt =>
            dropZone.addEventListener(evt, (e) => {
                e.preventDefault();
                dropZone.classList.remove("dragover");
            })
        );

        dropZone.addEventListener("drop", (e) => {
            const files = e.dataTransfer.files;
            if (files.length > 0) {
                fileInput.files = files;
                submitUpload();
            }
        });

        fileInput.addEventListener("change", () => {
            if (fileInput.files.length > 0) {
                submitUpload();
            }
        });

        function submitUpload() {
            const file = fileInput.files[0];
            if (!file) return;

            const formData = new FormData(uploadForm);
            const xhr = new XMLHttpRequest();
            xhr.open("POST", uploadForm.action, true);

            progressWrap.classList.remove("d-none");
            progressLabel.textContent = `Uploading ${file.name}…`;

            xhr.upload.addEventListener("progress", (e) => {
                if (e.lengthComputable) {
                    const pct = Math.round((e.loaded / e.total) * 100);
                    progressBar.style.width = pct + "%";
                    progressLabel.textContent = `Uploading ${file.name}… ${pct}%`;
                }
            });

            xhr.onload = () => {
                // The Upload action redirects back to the dashboard; reload to show the new file.
                window.location.reload();
            };
            xhr.onerror = () => {
                progressLabel.textContent = "Upload failed. Please try again.";
            };

            xhr.send(formData);
        }
    }

    // Search
    const searchBox = document.getElementById("searchBox");
    if (searchBox) {
        searchBox.addEventListener("input", () => {
            const term = searchBox.value.toLowerCase();
            document.querySelectorAll("#mineTable tbody tr").forEach(row => {
                const name = row.getAttribute("data-name") || "";
                row.style.display = name.includes(term) ? "" : "none";
            });
        });
    }

    // Sort
    document.querySelectorAll(".sortable").forEach(header => {
        let ascending = true;
        header.addEventListener("click", () => {
            const key = header.getAttribute("data-key");
            const table = document.getElementById("mineTable");
            const tbody = table.querySelector("tbody");
            const rows = Array.from(tbody.querySelectorAll("tr"));

            rows.sort((a, b) => {
                const av = a.getAttribute("data-" + key);
                const bv = b.getAttribute("data-" + key);
                const an = Number(av), bn = Number(bv);
                const cmp = !isNaN(an) && !isNaN(bn) ? an - bn : av.localeCompare(bv);
                return ascending ? cmp : -cmp;
            });

            ascending = !ascending;
            rows.forEach(r => tbody.appendChild(r));
        });
    });

    // Share modal population
    const shareModal = document.getElementById("shareModal");
    if (shareModal) {
        shareModal.addEventListener("show.bs.modal", async (event) => {
            const button = event.relatedTarget;
            const fileId = button.getAttribute("data-file-id");
            const fileName = button.getAttribute("data-file-name");

            document.getElementById("shareFileId").value = fileId;
            document.getElementById("shareFileName").textContent = fileName;

            const sharesList = document.getElementById("sharesList");
            sharesList.textContent = "Loading…";
            try {
                const resp = await fetch(`/Files/Shares?id=${fileId}`);
                sharesList.innerHTML = await resp.text();
            } catch {
                sharesList.textContent = "Could not load current access.";
            }
        });
    }
})();
