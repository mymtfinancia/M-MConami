const { computed } = Vue;

export const TomSelectAjax = {
    template: `<select class="form-control" :value="modelValue" v-on:input="$emit('update:modelValue', $event.target.value)" ><slot></slot></select>`,
    emits: ['update:modelValue'],
    props: {
        modelValue: [String, Number], //VUE INTERNAL
        sourceUrl: String,
        max: {
            type: Number,
            default: 50
        },
        initName: String,
        preload: {
            type: Boolean,
            default: true
        },
        valueField: {
            type: String,
            default: 'id'
        },
        labelField: {
            type: String,
            default: 'name'
        },
        searchField: {
            type: Array,
            default: ['name']
        },
        optionTemplate: Function
    },
    data: function () {
        return {
            First: false
        }
    },
    mounted: function () {
        const vue = this;
        if (this.modelValue)
            this.$el.innerHTML = `<option value="${this.modelValue}" selected>${this.initName}</option>`;

        new window.TomSelect(this.$el, {
            maxItems: 1,
            maxOptions: 100,
            valueField: vue.valueField,
            searchField: vue.searchField,
            labelField: vue.labelField,
            preload: this.preload,
            controlInput: `<input readonly type="password" onfocus="if (this.hasAttribute('readonly')) { this.removeAttribute('readonly');this.blur();this.focus();}">`,
            // fetch remote data
            load: function (query, callback) {
                var url = vue.sourceUrl + '?filter.query=' + encodeURIComponent(query) + '&count=' + vue.max;
                fetch(url)
                    .then(response => response.json())
                    .then(json => {
                        callback(json.Records ? json.Records : json);
                    }).catch(() => {
                        callback();
                    });

            },
            // custom rendering functions for options and items
            render: {
                option: function (item, escape) {
                    return vue.optionTemplate ? vue.optionTemplate(item, escape) : `
                            <div class="py-2 d-flex">
                                ${escape(item[vue.labelField])}
                            </div>`;
                },
                option_create: function (data, escape) {
                    return '<div class="create pt-2 pb-2"><i class="fa fa-plus"></i> Agregar <strong>' + escape(data.input) + '</strong> como nueva opci&oacute;n&hellip;</div>';
                },
                loading_more: function (data, escape) {
                    return `<div class="loading-more-results py-2 d-flex align-items-center"><div class="spinner"></div> Cargando m&aacute;s opciones... </div>`;
                },
                no_results: function (data, escape) {
                    return '<div class="no-results">Sin resultados para "' + escape(data.input) + '"</div>';
                },
                no_more_results: function (data, escape) {
                    return `<div class="no-more-results">No hay mas resultados</div>`;
                }
                /*item: function (item, escape) {
                    return `<div class="py-2 d-flex">
                            <div class="icon me-3">
                                <img class="img-fluid" src="${item.owner.avatar_url}" />
                            </div>
                            <div>
                                <div class="mb-1">
                                    <span class="h4">
                                        ${escape(item.name)}
                                    </span>
                                    <span class="text-muted">by ${escape(item.owner.login)}</span>
                                </div>
                                    <div class="description">${escape(item.description)}</div>
                            </div>
                        </div>`;
                }*/
            },
        });
    }
}

export const DataTable = {
    template: '<div class="table-responsive"><slot></slot></div>',
    props: {
        sourceUrl: String,
        columns: Array,
        custom: Object,
        filtroSucursal: Number
    },
    mounted: function () {
        const table = this.$el.firstElementChild;
        const dataTable = $(table).DataTable({
            processing: true,
            serverSide: true,
            ajax: {
                url: this.sourceUrl,
                type: 'POST',
                dataType: 'json',
                data: (d) => {
                    d.filtroSucursal = this.filtroSucursal;
                }
            },
            columns: this.columns,
            language: {
                search: "Buscar:",
                lengthMenu: "Mostrar _MENU_ registros",
                info: "Mostrando registros del _START_ al _END_ de un total de _TOTAL_",
                infoEmpty: "Mostrando 0 registros",
                infoFiltered: "(filtrados de un total de _MAX_ registros)",
                zeroRecords: "No se encontraron registros",
                emptyTable: "No existen registros asociados",
                processing: "Procesando...",
                loadingRecords: "Obteniendo registros...",
                paginate: {
                    first: "Primero",
                    previous: "Anterior",
                    next: "Siguiente",
                    last: "Último"
                }
            },
            ...this.custom
        });

        // Escuchar el evento cuando se recibe respuesta del servidor
        $(table).on('xhr.dt', (e, settings, json, xhr) => {
            if (json && json.totalSum !== undefined) {
                this.totalSum = json.totalSum.toLocaleString('en-US', {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                });
            }
        });

        dataTable.columns.adjust().draw();
    }
};


export const DropZone = {
    template: `<form :action="target" class="dropzone">
                    <div class="dz-message needsclick">
                        <i class="ion" :class="ionIcon"></i> {{msg}}
                    </div>
                    <div class="fallback">
                        <input name="file" type="file" multiple>
                    </div>
              </form>`,
    props: {
        target: String,
        maxFiles: {
            type: Number,
            default: 1
        },
        acceptedFiles: {
            type: String,
            default: 'image/*'
        },
        msg: String,
        ionIcon: String,
        previewTemplate: {
            type: String,
            default: '<div class="dz-preview dz-file-preview">' +
                '  <div class="dz-details">' +
                '    <div class="dz-thumbnail">' +
                '      <img data-dz-thumbnail>' +
                '      <span class="dz-nopreview">No preview</span>' +
                '      <div class="dz-success-mark"></div>' +
                '      <div class="dz-error-mark"></div>' +
                '      <div class="dz-error-message"><span data-dz-errormessage></span></div>' +
                '      <div class="progress"><div class="progress-bar progress-bar-primary" role="progressbar" aria-valuemin="0" aria-valuemax="100" data-dz-uploadprogress></div></div>' +
                '    </div>' +
                '    <div class="dz-filename" data-dz-name></div>' +
                '    <div class="dz-size" data-dz-size></div>' +
                '  </div>' +
                '</div>'
        }
    },
    mounted: function () {
        const vue = this;

        const dropzone = new Dropzone(this.$el, {
            maxFiles: this.maxFiles,
            maxFilesize: 10,
            thumbnailWidth: 80,
            thumbnailHeight: 80,
            parallelUploads: 1,
            resizeWidth: 3000,
            resizeHeight: 3000,
            previewTemplate: this.previewTemplate,
            autoQueue: true,
            acceptedFiles: this.acceptedFiles
        });
        dropzone.on("sending", function (file, xhr, data) {
            vue.$emit("sending", file, xhr, data);
        });
        dropzone.on("success", function (file, response) {
            vue.$emit("success", file, response);
        });
    }
}

export const Gallery = {
    template: ` <div class="row w-100 photoswipe-section" itemtype="http://schema.org/ImageGallery" itemscope>
                    <figure v-for="image in ImageCollection" :key="image" itemprop="associatedMedia" itemscope itemtype="http://schema.org/ImageObject" class="col-sm-3">
                        <a :href="GetImageUrl(image, false)" itemprop="contentUrl" data-size="1920x1280">
                            <img :src='GetImageUrl(image, true)' itemprop="thumbnail" alt="Foto">
                        </a>
                    </figure>
                </div>`,
    props: {
        url: {
            type: String,
            default: '/Core/FileData/GetFile/'
        },
        images: Array,
        files: Array,
        thumbWidth: Number
    },
    setup(props) {
        const ImageCollection = computed(() => props.files ? props.files : props.images);
        const PreviewParam = computed(() => props.thumbWidth ? "?width=" + props.thumbWidth : '');

        const BaseUrl = computed(() => {
            const baseUrl = props.url.replace("\\", "/");
            return baseUrl.endsWith("/") ? baseUrl : baseUrl + "/";
        });

        function GetImageUrl(img, preview) {
            //Identificando tipo de imagen, FileId, Base64 o URL.
            let image = img; //La imagen es ya una url.

            if (typeof img === "object") {
                if (img.fileDataId && img.extension)
                    image = img.fileDataId + "." + img.extension;
                else
                    image = img.Url;
            }

            //Redimension Query
            let query = '';
            if (preview)
                query = PreviewParam.value;

            return image.startsWith("data:") ? image : BaseUrl.value + image + query;
        }

        return {
            ImageCollection,
            BaseUrl,
            PreviewParam,
            GetImageUrl
        }
    }
}
export const GalleryDesem = {
    template: ` <div class="row w-100 photoswipe-section" itemtype="http://schema.org/ImageGallery" itemscope>
            <figure v-for="image in ImageCollection" :key="image" itemprop="associatedMedia" itemscope itemtype="http://schema.org/ImageObject" class="col-sm-3 text-center">
                <a :href="GetImageUrl(image, false)" itemprop="contentUrl" data-size="1920x1280">
                    <img :src='GetImageUrl(image, true)' itemprop="thumbnail" alt="Foto">
                </a>
               <span
            v-if="puedeEliminar"
            @click="deleteImage(image)"
            class="btn btn-outline-danger eliminar-foto mt-2"
            style="cursor:pointer;">
            <i class="fa fa-trash"></i> Eliminar
        </span>

            </figure>
        </div>
    `,
    props: {
        url: {
            type: String,
            default: '/Core/FileData/GetFile/'
        },
        images: Array,
        files: Array,
        thumbWidth: Number,
        puedeEliminar: Boolean
    },
    emits: ['delete'],
    setup(props, { emit }) {
        const ImageCollection = computed(() => props.files ? props.files : props.images);
        const PreviewParam = computed(() => props.thumbWidth ? "?width=" + props.thumbWidth : '');

        const BaseUrl = computed(() => {
            const baseUrl = props.url.replace("\\", "/");
            return baseUrl.endsWith("/") ? baseUrl : baseUrl + "/";
        });

        function GetImageUrl(img, preview) {
            let image = img;
            if (typeof img === "object") {
                if (img.fileDataId && img.extension)
                    image = img.fileDataId + "." + img.extension;
                else
                    image = img.Url;
            }

            let query = '';
            if (preview)
                query = PreviewParam.value;

            return image.startsWith("data:") ? image : BaseUrl.value + image + query;
        }

        function deleteImage(img) {

            if (img.fileDataId && img.extension) {
                emit('delete', {
                    id: img.fileDataId,
                    extension: img.extension
                });
            } else {
                emit('delete', img); // fallback
            }
        }

        return {
            ImageCollection,
            BaseUrl,
            PreviewParam,
            GetImageUrl,
            deleteImage
        }
    }
};
