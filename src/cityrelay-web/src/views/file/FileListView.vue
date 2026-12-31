<template>
  <div class="page-container">
    <div class="page-card">
      <div class="page-header">
        <h3>我的文件</h3>
        <el-button type="primary" @click="openUploadDialog">上传文件</el-button>
      </div>

      <el-form :inline="true" @submit.prevent>
        <el-form-item label="分类">
          <el-select v-model="filters.category" placeholder="全部" clearable style="width: 140px">
            <el-option
              v-for="(label, value) in FileCategoryLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="filters.status" placeholder="全部" clearable style="width: 120px">
            <el-option
              v-for="(label, value) in FileStatusLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="loading" @click="search">查询</el-button>
          <el-button @click="resetFilters">重置</el-button>
        </el-form-item>
      </el-form>

      <el-table v-loading="loading" :data="files" border>
        <el-table-column prop="fileNo" label="文件编号" width="160" />
        <el-table-column prop="originalFileName" label="文件名" min-width="180" show-overflow-tooltip />
        <el-table-column label="分类" width="110">
          <template #default="{ row }">{{ labelOf(FileCategoryLabels, row.fileCategory) }}</template>
        </el-table-column>
        <el-table-column prop="contentType" label="内容类型" width="140" />
        <el-table-column label="大小" width="100">
          <template #default="{ row }">{{ formatFileSize(row.fileSize) }}</template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="statusTag(row.fileStatus)" size="small">
              {{ labelOf(FileStatusLabels, row.fileStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="上传时间" width="170">
          <template #default="{ row }">{{ formatDateTime(row.uploadedAt) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="160" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="download(row)">下载</el-button>
            <el-button
              v-if="row.fileStatus !== FileStatus.Deleted"
              link
              type="danger"
              @click="remove(row)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="pagination-bar">
        <el-pagination
          v-model:current-page="pageNumber"
          v-model:page-size="pageSize"
          :total="total"
          :page-sizes="[10, 20, 50]"
          layout="total, sizes, prev, pager, next"
          @current-change="load"
          @size-change="onSizeChange"
        />
      </div>
    </div>

    <el-dialog v-model="uploadDialogVisible" title="上传文件" width="460px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="文件分类" required>
          <el-select v-model="uploadCategory" style="width: 100%">
            <el-option
              v-for="value in UploadableFileCategories"
              :key="value"
              :label="FileCategoryLabels[value]"
              :value="value"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="文件" required>
          <input ref="fileInputRef" type="file" @change="onFileSelected" />
          <div v-if="selectedFile" class="muted" style="margin-top: 4px">
            已选择：{{ selectedFile.name }}（{{ formatFileSize(selectedFile.size) }}）
          </div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="uploadDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="uploading" @click="confirmUpload">上传</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { deleteFileApi, getFilePageApi, uploadFileApi } from '@/api'
import { downloadBlob } from '@/api/http'
import type { FileMetadataDto } from '@/types/models'
import {
  FileCategoryLabels,
  FileStatus,
  FileStatusLabels,
  UploadableFileCategories,
  labelOf
} from '@/types/enums'
import { formatDateTime, formatFileSize } from '@/utils/format'

const loading = ref(false)
const files = ref<FileMetadataDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const filters = reactive({
  category: null as number | null,
  status: null as number | null
})

const uploadDialogVisible = ref(false)
const uploadCategory = ref(1)
const selectedFile = ref<File | null>(null)
const fileInputRef = ref<HTMLInputElement | null>(null)
const uploading = ref(false)

function statusTag(status: number): 'success' | 'info' | 'danger' {
  if (status === FileStatus.Active) return 'success'
  if (status === FileStatus.StorageError) return 'danger'
  return 'info'
}

onMounted(load)

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getFilePageApi({
      category: filters.category,
      status: filters.status,
      pageNumber: pageNumber.value,
      pageSize: pageSize.value
    })
    files.value = result.items
    total.value = result.totalCount
  } catch {
    files.value = []
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.category = null
  filters.status = null
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function openUploadDialog(): void {
  uploadCategory.value = 1
  selectedFile.value = null
  if (fileInputRef.value) {
    fileInputRef.value.value = ''
  }
  uploadDialogVisible.value = true
}

function onFileSelected(event: Event): void {
  const input = event.target as HTMLInputElement
  selectedFile.value = input.files?.[0] ?? null
}

async function confirmUpload(): Promise<void> {
  if (!selectedFile.value) {
    ElMessage.warning('请选择要上传的文件')
    return
  }
  uploading.value = true
  try {
    await uploadFileApi(selectedFile.value, uploadCategory.value)
    uploadDialogVisible.value = false
    ElMessage.success('文件已上传')
    pageNumber.value = 1
    await load()
  } catch {
    // 已统一提示。
  } finally {
    uploading.value = false
  }
}

async function download(row: FileMetadataDto): Promise<void> {
  try {
    const { blob, fileName } = await downloadBlob(`/api/files/${row.id}/content`)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName || row.originalFileName
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(url)
  } catch {
    // 已统一提示。
  }
}

async function remove(row: FileMetadataDto): Promise<void> {
  try {
    await ElMessageBox.confirm('确认删除该文件吗？存在业务引用时将被拒绝。', '删除文件', {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await deleteFileApi(row.id)
    ElMessage.success('文件已删除')
    await load()
  } catch {
    // 已统一提示。
  }
}
</script>
