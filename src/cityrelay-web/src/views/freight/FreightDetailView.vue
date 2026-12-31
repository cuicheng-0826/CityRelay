<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else-if="freight">
      <div class="page-card">
        <div class="page-header">
          <h3>货源详情</h3>
          <el-space wrap>
            <el-button @click="router.push('/freights')">返回列表</el-button>
            <el-button v-if="canEdit" @click="router.push(`/freights/${freight.id}/edit`)">
              修改
            </el-button>
            <el-button v-if="canSubmitAudit" type="primary" :loading="submittingAudit" @click="submitAudit">
              提交审核
            </el-button>
            <el-button
              v-if="freight.freightStatus === FreightStatus.Recruiting"
              type="warning"
              @click="changeStatus(FreightStatus.Paused, '暂停')"
            >
              暂停
            </el-button>
            <el-button
              v-if="freight.freightStatus === FreightStatus.Paused"
              type="primary"
              @click="changeStatus(FreightStatus.Recruiting, '恢复')"
            >
              恢复
            </el-button>
            <el-button v-if="canOffline" type="danger" @click="changeStatus(FreightStatus.Offline, '下架')">
              下架
            </el-button>
            <el-button v-if="canExpire" type="danger" @click="changeStatus(FreightStatus.Expired, '置过期')">
              置过期
            </el-button>
          </el-space>
        </div>

        <el-descriptions :column="3" border>
          <el-descriptions-item label="货源编号">{{ freight.freightNo }}</el-descriptions-item>
          <el-descriptions-item label="货源标题" :span="2">{{ freight.freightTitle }}</el-descriptions-item>
          <el-descriptions-item label="货物名称">{{ freight.cargoName }}</el-descriptions-item>
          <el-descriptions-item label="货物描述" :span="2">
            {{ freight.cargoDescription || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="货物类型">{{ freight.cargoType ?? '-' }}</el-descriptions-item>
          <el-descriptions-item label="重量">
            {{ freight.weight !== null ? `${freight.weight} ${unitLabel(WeightUnitOptions, freight.weightUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="体积">
            {{ freight.volume !== null ? `${freight.volume} ${unitLabel(VolumeUnitOptions, freight.volumeUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="数量">
            {{ freight.quantity !== null ? `${freight.quantity} ${unitLabel(QuantityUnitOptions, freight.quantityUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="起点">
            {{ freight.originProvinceCode }} / {{ freight.originCityCode }}
            {{ freight.originDistrictCode ? `/ ${freight.originDistrictCode}` : '' }}
          </el-descriptions-item>
          <el-descriptions-item label="终点" :span="2">
            {{ freight.destinationProvinceCode }} / {{ freight.destinationCityCode }}
            {{ freight.destinationDistrictCode ? `/ ${freight.destinationDistrictCode}` : '' }}
          </el-descriptions-item>
          <el-descriptions-item label="起点详细地址">{{ freight.originAddress || '-' }}</el-descriptions-item>
          <el-descriptions-item label="终点详细地址" :span="2">
            {{ freight.destinationAddress || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货联系人">
            {{ freight.loadingContactName || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货联系电话">
            {{ freight.loadingContactPhone || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="卸货联系人">
            {{ freight.unloadingContactName || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="卸货联系电话" :span="2">
            {{ freight.unloadingContactPhone || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货时间">
            {{ labelOf(FreightLoadingTimeTypeLabels, freight.loadingTimeType) }}
            <span v-if="freight.loadingTimeType === FreightLoadingTimeType.SpecifiedRange">
              （{{ formatDateTime(freight.loadingStartAt) }} ~ {{ formatDateTime(freight.loadingEndAt) }}）
            </span>
          </el-descriptions-item>
          <el-descriptions-item label="车辆要求">
            车型：{{ freight.requiredVehicleType ? labelOf(VehicleTypeLabels, freight.requiredVehicleType) : '不限' }}，
            车长：{{ freight.requiredVehicleLength ?? '不限' }} 米，
            载重：{{ freight.requiredLoadWeight ?? '不限' }} 吨
          </el-descriptions-item>
          <el-descriptions-item label="定价">
            {{ labelOf(FreightPricingTypeLabels, freight.pricingType) }}
            （{{ formatMoney(freight.expectedPrice, freight.currencyCode) }}）
          </el-descriptions-item>
          <el-descriptions-item label="可见性">
            {{ labelOf(FreightVisibilityTypeLabels, freight.visibilityType) }}
          </el-descriptions-item>
          <el-descriptions-item label="货源状态">
            <el-tag :type="statusTag(freight.freightStatus)" size="small">
              {{ labelOf(FreightStatusLabels, freight.freightStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="审核状态">
            <el-tag :type="auditTag(freight.auditStatus)" size="small">
              {{ labelOf(FreightAuditStatusLabels, freight.auditStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="货源版本">V{{ freight.freightVersion }}</el-descriptions-item>
          <el-descriptions-item label="最近审核意见">{{ freight.lastAuditRemark || '-' }}</el-descriptions-item>
          <el-descriptions-item label="发布时间">{{ formatDateTime(freight.publishedAt) }}</el-descriptions-item>
          <el-descriptions-item label="过期时间">{{ formatDateTime(freight.expiresAt) }}</el-descriptions-item>
          <el-descriptions-item label="创建时间">{{ formatDateTime(freight.createdAt) }}</el-descriptions-item>
          <el-descriptions-item label="更新时间">{{ formatDateTime(freight.updatedAt) }}</el-descriptions-item>
        </el-descriptions>
      </div>

      <div class="page-card">
        <el-tabs v-model="activeTab">
          <el-tab-pane label="收到的报价" name="quotations">
            <div class="toolbar">
              <span class="muted">接受报价后将创建成交记录，其他报价自动失效。</span>
              <span class="toolbar-spacer" />
              <el-button size="small" :loading="loadingQuotations" @click="loadQuotations">
                刷新
              </el-button>
            </div>
            <el-table v-loading="loadingQuotations" :data="quotations" border>
              <el-table-column prop="quotationNo" label="报价编号" width="160" />
              <el-table-column label="车辆" width="140">
                <template #default="{ row }">
                  {{ row.vehiclePlateNumberSnapshot }}
                  （{{ labelOf(VehicleTypeLabels, row.vehicleTypeSnapshot) }}）
                </template>
              </el-table-column>
              <el-table-column label="报价金额" width="130">
                <template #default="{ row }">{{ formatMoney(row.quotationAmount, row.currencyCode) }}</template>
              </el-table-column>
              <el-table-column label="状态" width="110">
                <template #default="{ row }">
                  <el-tag :type="quotationStatusTag(row.quotationStatus)" size="small">
                    {{ labelOf(QuotationStatusLabels, row.quotationStatus) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="negotiationRound" label="议价轮次" width="90" />
              <el-table-column label="提交时间" width="170">
                <template #default="{ row }">{{ formatDateTime(row.submittedAt) }}</template>
              </el-table-column>
              <el-table-column label="操作" width="240" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click="router.push(`/quotations/${row.id}`)">
                    详情
                  </el-button>
                  <el-button
                    v-if="canAcceptQuotation(row)"
                    link
                    type="success"
                    @click="acceptQuotation(row)"
                  >
                    接受
                  </el-button>
                  <el-button
                    v-if="canNegotiate(row)"
                    link
                    type="primary"
                    @click="openNegotiate(row)"
                  >
                    议价
                  </el-button>
                  <el-button v-if="canRejectQuotation(row)" link type="danger" @click="openReject(row)">
                    拒绝
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-tab-pane>

          <el-tab-pane label="成交记录" name="deals">
            <el-table v-loading="loadingDeals" :data="deals" border>
              <el-table-column prop="dealNo" label="成交编号" width="180" />
              <el-table-column label="成交金额" width="140">
                <template #default="{ row }">{{ formatMoney(row.dealAmount, row.currencyCode) }}</template>
              </el-table-column>
              <el-table-column label="成交状态" width="120">
                <template #default="{ row }">
                  <el-tag :type="dealStatusTag(row.dealStatus)" size="small">
                    {{ labelOf(FreightDealStatusLabels, row.dealStatus) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="成交时间" width="180">
                <template #default="{ row }">{{ formatDateTime(row.acceptedAt) }}</template>
              </el-table-column>
              <el-table-column label="操作" width="120">
                <template #default="{ row }">
                  <el-button link type="primary" @click="router.push(`/deals/${row.id}`)">
                    查看详情
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
            <div v-if="!loadingDeals && deals.length === 0" class="empty-tip">暂无成交记录</div>
          </el-tab-pane>

          <el-tab-pane label="附件" name="attachments">
            <div class="toolbar">
              <el-button type="primary" size="small" @click="openAttachmentDialog">添加附件</el-button>
            </div>
            <el-table v-loading="loadingAttachments" :data="attachments" border>
              <el-table-column label="类型" width="120">
                <template #default="{ row }">
                  {{ labelOf(FreightAttachmentTypeLabels, row.attachmentType) }}
                </template>
              </el-table-column>
              <el-table-column prop="originalFileName" label="文件名" min-width="180">
                <template #default="{ row }">{{ row.originalFileName || `文件 #${row.fileId}` }}</template>
              </el-table-column>
              <el-table-column label="大小" width="110">
                <template #default="{ row }">{{ formatFileSize(row.fileSize) }}</template>
              </el-table-column>
              <el-table-column prop="sortOrder" label="排序" width="80" />
              <el-table-column label="操作" width="160">
                <template #default="{ row }">
                  <el-button link type="primary" @click="downloadAttachment(row)">下载</el-button>
                  <el-button link type="danger" @click="removeAttachment(row)">移除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-tab-pane>

          <el-tab-pane v-if="supportsTargets" label="指定司机" name="targets">
            <div class="toolbar">
              <el-input
                v-model="targetDriverIdInput"
                placeholder="输入司机档案 ID"
                style="width: 200px"
                clearable
              />
              <el-button type="primary" size="small" :loading="addingTarget" @click="addTarget">
                添加指定司机
              </el-button>
              <span class="muted">仅「仅指定司机可见」或「公开并指定司机优先」模式下可维护名单。</span>
            </div>
            <el-table v-loading="loadingTargets" :data="targets" border>
              <el-table-column prop="targetDriverId" label="司机档案 ID" width="140" />
              <el-table-column prop="targetDriverName" label="司机姓名" width="160">
                <template #default="{ row }">{{ row.targetDriverName || '-' }}</template>
              </el-table-column>
              <el-table-column label="添加时间" width="180">
                <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
              </el-table-column>
              <el-table-column label="操作" width="120">
                <template #default="{ row }">
                  <el-button link type="danger" @click="removeTarget(row)">移除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-tab-pane>

          <el-tab-pane label="审核历史" name="audit">
            <el-table v-loading="loadingAuditHistory" :data="auditHistory" border>
              <el-table-column label="动作" width="110">
                <template #default="{ row }">{{ labelOf(AuditActionTypeLabels, row.auditAction) }}</template>
              </el-table-column>
              <el-table-column label="状态变化" width="180">
                <template #default="{ row }">
                  {{ row.previousAuditStatus === null ? '-' : labelOf(FreightAuditStatusLabels, row.previousAuditStatus) }}
                  →
                  {{ labelOf(FreightAuditStatusLabels, row.currentAuditStatus) }}
                </template>
              </el-table-column>
              <el-table-column prop="freightVersion" label="版本" width="80" />
              <el-table-column label="审核意见" min-width="200">
                <template #default="{ row }">{{ row.auditRemark || '-' }}</template>
              </el-table-column>
              <el-table-column label="操作人类型" width="140">
                <template #default="{ row }">{{ labelOf(AuditOperatorTypeLabels, row.operatorType) }}</template>
              </el-table-column>
              <el-table-column label="时间" width="180">
                <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
              </el-table-column>
            </el-table>
          </el-tab-pane>
        </el-tabs>
      </div>
    </template>

    <div v-else class="page-card empty-tip">货源不存在或无权查看。</div>

    <el-dialog v-model="rejectDialogVisible" title="拒绝报价" width="460px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="拒绝原因">
          <el-input v-model="rejectReason" type="textarea" :rows="3" maxlength="500" placeholder="选填" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="rejectDialogVisible = false">取消</el-button>
        <el-button type="danger" :loading="quotationActionLoading" @click="confirmReject">确认拒绝</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="negotiateDialogVisible" title="发起议价" width="460px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="议价金额">
          <el-input-number v-model="negotiateAmount" :min="0" :precision="2" :step="10" style="width: 100%" />
        </el-form-item>
        <el-form-item label="议价说明">
          <el-input v-model="negotiateRemark" type="textarea" :rows="2" maxlength="500" placeholder="选填" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="negotiateDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="quotationActionLoading" @click="confirmNegotiate">
          提交议价
        </el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="attachmentDialogVisible" title="添加附件" width="460px">
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="附件类型">
          <el-select v-model="attachmentType" style="width: 100%">
            <el-option
              v-for="(label, value) in FreightAttachmentTypeLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="文件">
          <FileUploadField
            v-model="attachmentFileId"
            :category="attachmentType === FreightAttachmentType.CargoImage ? FileCategory.FreightImage : FileCategory.FreightAttachment"
            button-text="上传文件"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="attachmentDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="addingAttachment" @click="confirmAddAttachment">
          添加
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  acceptQuotationApi,
  addFreightAttachmentApi,
  addFreightTargetApi,
  changeFreightStatusApi,
  getDealsByFreightApi,
  getFreightApi,
  getFreightAttachmentsApi,
  getFreightAuditHistoryApi,
  getFreightTargetsApi,
  getQuotationsByFreightApi,
  proposeNegotiationApi,
  rejectQuotationApi,
  removeFreightAttachmentApi,
  removeFreightTargetApi,
  submitFreightAuditApi
} from '@/api'
import { downloadBlob } from '@/api/http'
import FileUploadField from '@/components/FileUploadField.vue'
import type {
  FreightAttachmentDto,
  FreightAuditRecordDto,
  FreightDealDto,
  FreightDto,
  FreightTargetDto,
  QuotationDto
} from '@/types/models'
import {
  AuditActionTypeLabels,
  AuditOperatorTypeLabels,
  FileCategory,
  FreightAttachmentType,
  FreightAttachmentTypeLabels,
  FreightAuditStatus,
  FreightAuditStatusLabels,
  FreightDealStatus,
  FreightDealStatusLabels,
  FreightLoadingTimeType,
  FreightLoadingTimeTypeLabels,
  FreightPricingTypeLabels,
  FreightStatus,
  FreightStatusLabels,
  FreightVisibilityType,
  FreightVisibilityTypeLabels,
  QuantityUnitOptions,
  QuotationStatus,
  QuotationStatusLabels,
  VehicleTypeLabels,
  VolumeUnitOptions,
  WeightUnitOptions,
  labelOf
} from '@/types/enums'
import { formatDateTime, formatFileSize, formatMoney } from '@/utils/format'

const route = useRoute()
const router = useRouter()

const freightId = computed(() => Number(route.params.freightId))
const loading = ref(true)
const freight = ref<FreightDto | null>(null)
const activeTab = ref('quotations')

const quotations = ref<QuotationDto[]>([])
const loadingQuotations = ref(false)
const deals = ref<FreightDealDto[]>([])
const loadingDeals = ref(false)
const attachments = ref<FreightAttachmentDto[]>([])
const loadingAttachments = ref(false)
const targets = ref<FreightTargetDto[]>([])
const loadingTargets = ref(false)
const auditHistory = ref<FreightAuditRecordDto[]>([])
const loadingAuditHistory = ref(false)

const submittingAudit = ref(false)
const quotationActionLoading = ref(false)
const rejectDialogVisible = ref(false)
const rejectReason = ref('')
const rejectTarget = ref<QuotationDto | null>(null)
const negotiateDialogVisible = ref(false)
const negotiateAmount = ref<number | null>(null)
const negotiateRemark = ref('')
const negotiateTarget = ref<QuotationDto | null>(null)

const attachmentDialogVisible = ref(false)
const attachmentType = ref<number>(FreightAttachmentType.CargoImage)
const attachmentFileId = ref<number | null>(null)
const addingAttachment = ref(false)

const targetDriverIdInput = ref('')
const addingTarget = ref(false)

const canEdit = computed(() => freight.value !== null && freight.value.freightStatus !== FreightStatus.Dealed)

const canSubmitAudit = computed(() => {
  const current = freight.value
  if (!current) return false
  return (
    current.freightStatus !== FreightStatus.Dealed &&
    (current.auditStatus === FreightAuditStatus.NotSubmitted ||
      current.auditStatus === FreightAuditStatus.Rejected)
  )
})

const canOffline = computed(() => {
  const status = freight.value?.freightStatus
  return (
    status === FreightStatus.Draft ||
    status === FreightStatus.PendingAudit ||
    status === FreightStatus.Recruiting ||
    status === FreightStatus.Paused
  )
})

const canExpire = computed(() => {
  const current = freight.value
  if (!current) return false
  if (current.freightStatus !== FreightStatus.Recruiting && current.freightStatus !== FreightStatus.Paused) {
    return false
  }
  return !!current.expiresAt && new Date(current.expiresAt).getTime() <= Date.now()
})

const supportsTargets = computed(() => {
  const visibility = freight.value?.visibilityType
  return (
    visibility === FreightVisibilityType.AssignedDriversOnly ||
    visibility === FreightVisibilityType.PublicWithAssignedDriversPriority
  )
})

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightStatus.Recruiting) return 'success'
  if (status === FreightStatus.Paused || status === FreightStatus.PendingAudit) return 'warning'
  if (status === FreightStatus.Dealed) return 'danger'
  return 'info'
}

function auditTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightAuditStatus.Approved) return 'success'
  if (status === FreightAuditStatus.Pending) return 'warning'
  if (status === FreightAuditStatus.Rejected) return 'danger'
  return 'info'
}

function quotationStatusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === QuotationStatus.Accepted || status === QuotationStatus.Dealed) return 'success'
  if (status === QuotationStatus.Negotiating || status === QuotationStatus.PendingShipperConfirmation) {
    return 'warning'
  }
  return 'info'
}

function dealStatusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightDealStatus.Active) return 'success'
  if (status === FreightDealStatus.CancellationPending) return 'warning'
  return 'info'
}

function unitLabel(options: Array<{ value: number; label: string }>, value: number | null): string {
  if (value === null) return ''
  return options.find((x) => x.value === value)?.label ?? String(value)
}

function canAcceptQuotation(q: QuotationDto): boolean {
  return (
    q.isActive &&
    (q.quotationStatus === QuotationStatus.PendingShipperConfirmation ||
      q.quotationStatus === QuotationStatus.Negotiating)
  )
}

function canNegotiate(q: QuotationDto): boolean {
  return q.isActive && q.quotationStatus === QuotationStatus.PendingShipperConfirmation
}

function canRejectQuotation(q: QuotationDto): boolean {
  return canAcceptQuotation(q)
}

onMounted(async () => {
  await loadFreight()
  await Promise.all([
    loadQuotations(),
    loadDeals(),
    loadAttachments(),
    loadTargets(),
    loadAuditHistory()
  ])
})

watch(activeTab, (tab) => {
  if (tab === 'quotations') void loadQuotations()
  if (tab === 'deals') void loadDeals()
  if (tab === 'attachments') void loadAttachments()
  if (tab === 'targets') void loadTargets()
  if (tab === 'audit') void loadAuditHistory()
})

async function loadFreight(): Promise<void> {
  loading.value = true
  try {
    freight.value = await getFreightApi(freightId.value)
  } catch {
    freight.value = null
  } finally {
    loading.value = false
  }
}

async function loadQuotations(): Promise<void> {
  loadingQuotations.value = true
  try {
    quotations.value = await getQuotationsByFreightApi(freightId.value)
  } catch {
    quotations.value = []
  } finally {
    loadingQuotations.value = false
  }
}

async function loadDeals(): Promise<void> {
  loadingDeals.value = true
  try {
    deals.value = await getDealsByFreightApi(freightId.value)
  } catch {
    deals.value = []
  } finally {
    loadingDeals.value = false
  }
}

async function loadAttachments(): Promise<void> {
  loadingAttachments.value = true
  try {
    attachments.value = await getFreightAttachmentsApi(freightId.value)
  } catch {
    attachments.value = []
  } finally {
    loadingAttachments.value = false
  }
}

async function loadTargets(): Promise<void> {
  if (!supportsTargets.value) {
    targets.value = []
    return
  }
  loadingTargets.value = true
  try {
    targets.value = await getFreightTargetsApi(freightId.value)
  } catch {
    targets.value = []
  } finally {
    loadingTargets.value = false
  }
}

async function loadAuditHistory(): Promise<void> {
  loadingAuditHistory.value = true
  try {
    auditHistory.value = await getFreightAuditHistoryApi(freightId.value)
  } catch {
    auditHistory.value = []
  } finally {
    loadingAuditHistory.value = false
  }
}

async function submitAudit(): Promise<void> {
  const current = freight.value
  if (!current) return
  try {
    await ElMessageBox.confirm('确认提交货源审核吗？审核通过后货源进入招募中。', '提交审核', {
      type: 'info'
    })
  } catch {
    return
  }
  submittingAudit.value = true
  try {
    await submitFreightAuditApi(current.id, current.rowVersion)
    await loadFreight()
    await loadAuditHistory()
    ElMessage.success('已提交审核')
  } catch {
    // 已统一提示。
  } finally {
    submittingAudit.value = false
  }
}

async function changeStatus(targetStatus: number, label: string): Promise<void> {
  const current = freight.value
  if (!current) return
  try {
    await ElMessageBox.confirm(`确认${label}该货源吗？`, `货源${label}`, { type: 'warning' })
  } catch {
    return
  }
  try {
    await changeFreightStatusApi(current.id, targetStatus, current.rowVersion)
    ElMessage.success(`已${label}`)
    await loadFreight()
  } catch {
    // 已统一提示。
  }
}

async function acceptQuotation(q: QuotationDto): Promise<void> {
  try {
    await ElMessageBox.confirm(
      `确认接受该报价（${formatMoney(q.quotationAmount, q.currencyCode)}）并创建成交记录吗？`,
      '接受报价',
      { type: 'warning' }
    )
  } catch {
    return
  }
  quotationActionLoading.value = true
  try {
    await acceptQuotationApi(q.id)
    ElMessage.success('已接受报价并创建成交')
    await Promise.all([loadFreight(), loadQuotations(), loadDeals()])
  } catch {
    // 已统一提示。
  } finally {
    quotationActionLoading.value = false
  }
}

function openReject(q: QuotationDto): void {
  rejectTarget.value = q
  rejectReason.value = ''
  rejectDialogVisible.value = true
}

async function confirmReject(): Promise<void> {
  const target = rejectTarget.value
  if (!target) return
  quotationActionLoading.value = true
  try {
    await rejectQuotationApi(target.id, { reason: rejectReason.value.trim() || null })
    rejectDialogVisible.value = false
    ElMessage.success('已拒绝报价')
    await loadQuotations()
  } catch {
    // 已统一提示。
  } finally {
    quotationActionLoading.value = false
  }
}

function openNegotiate(q: QuotationDto): void {
  negotiateTarget.value = q
  negotiateAmount.value = null
  negotiateRemark.value = ''
  negotiateDialogVisible.value = true
}

async function confirmNegotiate(): Promise<void> {
  const target = negotiateTarget.value
  if (!target) return
  if (negotiateAmount.value === null || negotiateAmount.value <= 0) {
    ElMessage.warning('请输入大于零的议价金额')
    return
  }
  quotationActionLoading.value = true
  try {
    await proposeNegotiationApi(target.id, {
      proposedAmount: negotiateAmount.value,
      remark: negotiateRemark.value.trim() || null
    })
    negotiateDialogVisible.value = false
    ElMessage.success('已发起议价')
    await loadQuotations()
  } catch {
    // 已统一提示。
  } finally {
    quotationActionLoading.value = false
  }
}

function openAttachmentDialog(): void {
  attachmentType.value = FreightAttachmentType.CargoImage
  attachmentFileId.value = null
  attachmentDialogVisible.value = true
}

async function confirmAddAttachment(): Promise<void> {
  if (!attachmentFileId.value) {
    ElMessage.warning('请先上传文件')
    return
  }
  addingAttachment.value = true
  try {
    await addFreightAttachmentApi(freightId.value, {
      fileId: attachmentFileId.value,
      attachmentType: attachmentType.value,
      sortOrder: attachments.value.length
    })
    attachmentDialogVisible.value = false
    ElMessage.success('附件已添加')
    await loadAttachments()
  } catch {
    // 已统一提示。
  } finally {
    addingAttachment.value = false
  }
}

async function downloadAttachment(row: FreightAttachmentDto): Promise<void> {
  try {
    const { blob, fileName } = await downloadBlob(`/api/files/${row.fileId}/content`)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName || row.originalFileName || `file-${row.fileId}`
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(url)
  } catch {
    // 已统一提示。
  }
}

async function removeAttachment(row: FreightAttachmentDto): Promise<void> {
  try {
    await ElMessageBox.confirm('确认移除该附件吗？仅解除与货源的关联，不删除文件记录。', '移除附件', {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await removeFreightAttachmentApi(freightId.value, row.id)
    ElMessage.success('附件已移除')
    await loadAttachments()
  } catch {
    // 已统一提示。
  }
}

async function addTarget(): Promise<void> {
  const driverId = Number(targetDriverIdInput.value)
  if (!Number.isInteger(driverId) || driverId <= 0) {
    ElMessage.warning('请输入正确的司机档案 ID')
    return
  }
  addingTarget.value = true
  try {
    await addFreightTargetApi(freightId.value, driverId)
    targetDriverIdInput.value = ''
    ElMessage.success('指定司机已添加')
    await loadTargets()
  } catch {
    // 已统一提示。
  } finally {
    addingTarget.value = false
  }
}

async function removeTarget(row: FreightTargetDto): Promise<void> {
  try {
    await ElMessageBox.confirm('确认从指定司机名单中移除该司机吗？', '移除指定司机', {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await removeFreightTargetApi(freightId.value, row.targetDriverId)
    ElMessage.success('已移除')
    await loadTargets()
  } catch {
    // 已统一提示。
  }
}
</script>
